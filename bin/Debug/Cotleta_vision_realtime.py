import os
import struct
import sys
import json
import time

import cv2
import numpy as np
import torch
from ultralytics import YOLO


class AppState:
    """Класс для хранения глобального состояния приложения"""

    def __init__(self):
        self.config_name = "main_config.json"
        self.program_locate = os.path.dirname(os.path.abspath(__file__))  # местоположение исполняемого файла
        self.main_config = self._load_main_config()  # базовый конфиг
        self.model_config = self._load_model_config()  # конфиг модели
        self.weights_dict = self._load_food_weights()  # словарь весов
        self._initialize_components()

    def _load_main_config(self):
        main_config_path = os.path.join(self.program_locate, self.config_name)

        """Загрузка конфигурации"""
        with open(main_config_path, 'r', encoding='utf-8') as f:
            return json.load(f)

    def _load_model_config(self):
        model_config_path = os.path.join(self.program_locate, self.main_config['model_config_name'])
        with open(model_config_path, 'r', encoding='utf-8') as f:
            return json.load(f)  # настройки для модели

    def _load_food_weights(self):
        '''Загрузка словаря весов'''
        weights_path = os.path.join(self.program_locate, self.main_config['weights_filename'])
        with open(weights_path, 'r', encoding='utf-8') as f:
            return json.load(f)

    def _initialize_components(self):
        """Инициализация всех компонентов"""

        # Загрузка модели
        model_path = os.path.join(
            self.program_locate,
            self.main_config['model_folder'],
            self.main_config['model_name']
        )
        self.model = YOLO(model_path)
        self.saved_model_name = self.main_config['model_name']

    def check_exmodel(self):
        """Перезагрузка если конфиг изменился"""
        new_config = self._load_main_config()

        # Проверяем, изменилась ли модель
        if new_config['model_name'] != self.saved_model_name:
            self.main_config = new_config
            self._initialize_components()  # Полная переинициализация


def write_err(text):
    print(f"[ERROR]: {text}", file=sys.stderr)


def write_debug(text):
    print(f"[Debug]: {text}", file=sys.stderr)


def read_binary_data(config: AppState):
    """
    Читает бинарные данные из stdin:
    - weight (4 bytes, float)
    - image size (4 bytes, int)
    - image data (N bytes)
    """
    try:
        # Читаем заголовок: 4 байта (float) + 4 байта (int)
        header = sys.stdin.buffer.read(8)
        if len(header) < 8:
            write_err('Incomplete header')
            return None, None

        # Распаковываем данные (little endian)
        weight = struct.unpack('<f', header[0:4])[0]  # float (4 bytes)
        image_size = struct.unpack('<i', header[4:8])[0]  # int (4 bytes)

        write_debug(f'Received weight: {weight}, image_size: {image_size}')

        # Проверяем размер изображения
        if image_size <= 0 or image_size > config.model_config["max_img_size"]:  # 50MB max
            write_err(f"Invalid image size: {image_size}")
            return None, None

        # Читаем данные изображения
        image_data = b''
        bytes_read = 0

        while bytes_read < image_size:
            chunk = sys.stdin.buffer.read(min(8192, image_size - bytes_read))
            if not chunk:
                break
            image_data += chunk
            bytes_read += len(chunk)
        write_debug(f'Read {len(image_data)} bytes of image data')

        if len(image_data) != image_size:
            write_err(f'Incomplete image data. Expected {image_size}, got {len(image_data)}')
            return None, None

        return image_data, weight

    except Exception as e:
        write_err(f'Fucked up reading binary data: {str(e)}')
        return None, None


def make_detection_verdict(yolo_result, real_weight: int,config: AppState, success: bool = None, predicted_weight: int = None,
                           error: float = None, confidence: float = None):
    detection_dict = {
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
        if any(kwarg is None for kwarg in (real_weight, success, predicted_weight, error, confidence)):
            all_kwpar = dict(success=success, predicted_weight=predicted_weight,
                             error=error, confidence=confidence)
            write_err(f'Some unfilled parameter: {all_kwpar}')
        detection_dict.update({"success": success,
                               "predicted_weight": predicted_weight,
                               "error": round(error, 4),
                               "confidence": round(confidence, 3)})
    return detection_dict


def calculate_predicted_weight(results, config:AppState):
    boxes = results[0].boxes
    names = results[0].names
    class_ids = boxes.cls.int().tolist()

    total = 0
    for cls_id in class_ids:
        class_name = names.get(cls_id, None)
        if class_name is None:
            write_err(f'Класс с ID {cls_id} не найден')
            continue
        weight = config.weights_dict[class_name]
        total += weight
    return total


def process_image(img, real_weight, config:AppState):
    config.check_exmodel()
    if not real_weight:
        results = config.model(img, verbose=False, deterministic=False)
        return make_detection_verdict(results, 0, config)

    confidence = config.model_config['start_confidence']
    confidence_step = config.model_config['confidence_step']
    min_confidence = config.model_config['min_confidence']
    max_confidence = config.model_config['max_confidence']
    allowed_deviation = config.model_config['allowed_err_rate']
    confidence_step_step = config.model_config['confidence_step_step']
    max_iterations = config.model_config['max_iterations']
    predicted_weight = None
    direction = 0
    iterations = 0
    success = False
    error = None

    while min_confidence <= confidence <= max_confidence and confidence_step > 0.04 and iterations < max_iterations:
        try:
            print(f"DEBUG: Processing image shape: {img.shape}", file=sys.stderr)
            print(f"DEBUG: Real weight: {real_weight}", file=sys.stderr)
            results = config.model(img, conf=confidence, verbose=False, deterministic=False)
        except Exception as e:
            print(f"[ERROR] Ошибка предсказания: {e}", file=sys.stderr)
            break
        predicted_weight = calculate_predicted_weight(results, config)
        error = abs(predicted_weight - real_weight) / real_weight

        print(f"[DEBUG] Итерация {iterations + 1}: conf={confidence:.3f}, "
              f"pred_weight={predicted_weight:.2f}, error={error:.4f}", file=sys.stderr)

        if error <= allowed_deviation:
            success = True
            break

        # Корректировка confidence
        if real_weight > predicted_weight:
            confidence -= confidence_step
            if direction == 1:
                confidence_step -= confidence_step_step
            direction = -1
        else:
            confidence += confidence_step
            if direction == -1:
                confidence_step -= confidence_step_step
            direction = 1

        iterations += 1
    return make_detection_verdict(results, real_weight, config, success, predicted_weight, error, confidence)


def main_loop(config:AppState):
    """Бесконечный цикл обработки"""

    # Отправляем сигнал готовности
    print("READY")
    print("DEBUG: Python processor started. Waiting for binary data...", file=sys.stderr)

    while True:
        try:
            # Читаем бинарные данные
            image_data, weight = read_binary_data(config)

            if image_data is None or weight is None:
                # Если данные некорректны, отправляем ошибку и продолжаем
                error_result = {"error": "Invalid binary data received"}
                print(json.dumps(error_result))
                continue

            # Обрабатываем данные
            nparr = np.frombuffer(image_data, np.uint8)
            img = cv2.imdecode(nparr, cv2.IMREAD_COLOR)
            if img is None:
                return {"error": "Failed to decode image"}
            result = process_image(img, weight, config)

            # Отправляем результат
            print(json.dumps(result))
            print("DEBUG: Result sent successfully", file=sys.stderr)
        except KeyboardInterrupt:
            print("DEBUG: Python processor stopped by user", file=sys.stderr)
            break
        except Exception as e:
            # В случае неожиданной ошибки
            error_result = {
                "error": f"Unexpected error: {str(e)}",
                "objects": []
            }
            print(json.dumps(error_result))
            print(f"DEBUG: Unexpected error: {str(e)}", file=sys.stderr)

            # Небольшая пауза перед следующей итерацией
            time.sleep(0.1)


if __name__ == "__main__":
    # Настраиваем unbuffered output для немедленной отправки
    sys.stdout.reconfigure(line_buffering=True)
    sys.stderr.reconfigure(line_buffering=True)
    program_config = AppState()
    main_loop(program_config)
