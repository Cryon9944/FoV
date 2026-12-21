import json
import os
import struct
import sys
import time

import cv2
import numpy as np
from ultralytics import YOLO


class AppState:
    def __init__(self):
        self.location = os.path.dirname(os.path.abspath(__file__))
        self.main_config = self._load("main_config.json")
        self.model_config = self._load(self.main_config["filenames"]["model_config"])
        self.weights_dict = self._load(self.main_config["filenames"]["weights"])
        self._load_model()

    def _load(self, filename):
        with open(os.path.join(self.location, filename), encoding="utf-8") as file:
            return json.load(file)

    def _load_model(self):
        config = self.main_config
        self.model = YOLO(os.path.join(self.location, config["model_folder"], config["model_name"]))
        self.saved_model_name = config["model_name"]
        self.is_detail_logging = config["detailed_python_logging"]

    def check_changes(self):
        config = self._load("main_config.json")
        if (config["model_name"] != self.saved_model_name or
                config["detailed_python_logging"] != self.is_detail_logging):
            self.main_config = config
            self._load_model()


def write_err(text):
    print(f"[ERROR]: {text}", file=sys.stderr)


def write_debug(text, config):
    if config.is_detail_logging:
        print(f"[Debug]: {text}", file=sys.stderr)


def read_binary_data(config):
    try:
        stream = sys.stdin.buffer
        header = stream.read(8)
        if len(header) < 8:
            write_err("Incomplete header")
            return None, None

        weight, image_size = struct.unpack("<fi", header)
        write_debug(f"Received weight: {weight}, image_size: {image_size}", config)
        if image_size <= 0 or image_size > config.model_config["max_img_size"]:
            write_err(f"Invalid image size: {image_size}")
            return None, None

        image_data = stream.read(image_size)
        write_debug(f"Read {len(image_data)} bytes of image data", config)
        if len(image_data) != image_size:
            write_err(f"Incomplete image data. Expected {image_size}, got {len(image_data)}")
            return None, None
        return image_data, weight
    except Exception as error:
        write_err(f"Fucked up reading binary data: {error}")
        return None, None


def make_detection_verdict(yolo_result, real_weight, config, success=None,
                           predicted_weight=None, error=None, confidence=None):
    detection = {
        "objects": [
            {
                "class": config.model.names[int(box.cls)],
                "confidence": float(box.conf),
                "bbox": box.xyxy[0].tolist()
            }
            for box in yolo_result[0].boxes
        ],
        "real_weight": real_weight
    }
    if real_weight:
        if any(value is None for value in (real_weight, success, predicted_weight, error, confidence)):
            write_err(f"Some unfilled parameter: {dict(success=success, predicted_weight=predicted_weight, error=error, confidence=confidence)}")
        detection.update({
            "success": success,
            "predicted_weight": predicted_weight,
            "error": round(error, 4),
            "confidence": round(confidence, 3)
        })
    return detection


def calculate_predicted_weight(results, config):
    names = results[0].names
    total = 0
    for class_id in results[0].boxes.cls.int().tolist():
        class_name = names.get(class_id, None)
        if class_name is None:
            write_err(f"Класс с ID {class_id} не найден")
            continue
        total += config.weights_dict[class_name]
    return total


def process_image(img, real_weight, config):
    config.check_changes()
    if not real_weight:
        results = config.model(img, verbose=False, deterministic=False)
        return make_detection_verdict(results, 0, config)

    real_weight -= 491
    cfg = config.model_config
    confidence = cfg["start_confidence"]
    step = cfg["confidence_step"]
    min_confidence = cfg["min_confidence"]
    max_confidence = cfg["max_confidence"]
    allowed_deviation = cfg["allowed_err_rate"]
    step_change = cfg["confidence_step_step"]
    max_iterations = cfg["max_iterations"]
    predicted_weight = None
    direction = 0
    iterations = 0
    success = False
    error = None

    while min_confidence <= confidence <= max_confidence and step > 0.04 and iterations < max_iterations:
        try:
            write_debug(f"Processing image shape: {img.shape}", config)
            write_debug(f"Real weight: {real_weight}", config)
            results = config.model(img, conf=confidence, verbose=False, deterministic=False)
        except Exception as exception:
            write_err(f"Ошибка предсказания: {exception}")
            break

        predicted_weight = calculate_predicted_weight(results, config)
        error = abs(predicted_weight - real_weight) / real_weight
        write_debug(f"iteration {iterations + 1}: conf={confidence:.3f}, "
                    f"pred_weight={predicted_weight:.2f}, error={error:.4f}", config)
        if error <= allowed_deviation:
            success = True
            break

        if real_weight > predicted_weight:
            confidence -= step
            if direction == 1:
                step -= step_change
            direction = -1
        else:
            confidence += step
            if direction == -1:
                step -= step_change
            direction = 1
        iterations += 1

    return make_detection_verdict(results, real_weight + 491, config,
                                  success, predicted_weight + 491, error, confidence)


def main_loop(config):
    print("READY")
    write_debug("Python processor started. Waiting for binary data...", config)
    while True:
        try:
            image_data, weight = read_binary_data(config)
            if image_data is None or weight is None:
                write_err("Invalid binary data received")
                print(json.dumps({"error": "Invalid binary data received"}))
                continue

            img = cv2.imdecode(np.frombuffer(image_data, np.uint8), cv2.IMREAD_COLOR)
            if img is None:
                write_err("Failed to decode image")
                print(json.dumps({"error": "Failed to decode image"}))
                continue

            result = process_image(img, weight, config)
            print(json.dumps(result))
            write_debug("Result sent successfully", config)
        except KeyboardInterrupt:
            write_debug("Python processor stopped by user", config)
            break
        except Exception as error:
            print(json.dumps({"error": f"Unexpected error: {str(error)}", "objects": []}))
            write_err(f"Unexpected error: {str(error)}")
            time.sleep(0.1)


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    sys.stderr.reconfigure(line_buffering=True)
    main_loop(AppState())
