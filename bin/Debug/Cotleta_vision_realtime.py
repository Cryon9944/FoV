import os
import sys
import json
import cv2
import numpy as np
import torch
from ultralytics import YOLO

CONFIG_NAME = "config.json"
model_dir = os.path.dirname(os.path.abspath(__file__))
config_path = os.path.join(model_dir, CONFIG_NAME)


def get_config(field: str = None):
    with open(config_path) as f:
        config = json.load(f)
    if field is None:
        return config
    return config[field]


tmp_config = get_config()
LOG_FILENAME = tmp_config['log_settings']["filename"]
MODEL_FOLDER = tmp_config["model_folder"]
MODEL_DIR = os.path.dirname(os.path.abspath(__file__))
saved_model = tmp_config['model_name']
WEIGHTS_FILENAME = tmp_config['weights_filename']
weights_fullpath = os.path.join(model_dir, WEIGHTS_FILENAME)

model_bytes = YOLO(os.path.join(MODEL_DIR, MODEL_FOLDER, saved_model))  # Предзагрузка модели

with open(weights_fullpath) as f:
    weights_dict = json.load(f)


def calculate_predicted_weight(results):
    global weights_dict
    boxes = results[0].boxes
    names = results[0].names
    class_ids = boxes.cls.int().tolist()

    total = 0
    for cls_id in class_ids:
        class_name = names.get(cls_id, None)
        if class_name is None:
            print(f"[WARN] Класс с ID {cls_id} не найден")
            continue
        weight = weights_dict.get(class_name, 0)
        if weight == 0:
            print(f"[WARN] Вес для класса '{class_name}' не найден")
            continue
        total += weight
    return total


def init_model():
    global model_bytes
    global saved_model
    selected_model = get_config('model_name')
    if selected_model != saved_model:
        model_path = os.path.join(MODEL_DIR, MODEL_FOLDER, selected_model)
        model_bytes = YOLO(model_path)
        saved_model = selected_model
        # Очистка видеопамяти (если используется GPU)
        if torch.cuda.is_available():
            torch.cuda.empty_cache()


def process_image(image_bytes, real_weight=None):
    if real_weight is None:
        img = cv2.imdecode(np.frombuffer(image_bytes, np.uint8), cv2.IMREAD_COLOR)
        init_model()
        results = model_bytes(img, verbose=False)
        return {
            "objects": [
                {
                    "class": model_bytes.names[int(box.cls)],
                    "confidence": float(box.conf),
                    "bbox": box.xyxy[0].tolist()
                }
                for box in results[0].boxes
            ]
        }
    global weights_dict
    confidence_step = 0.05
    min_confidence = 0.1
    max_confidence = 0.99
    allowed_deviation = 0.1  # 10% погрешность
    confidence_step_step = 0.005
    max_iterations = 30  # ограничение итераций
    confidence = 0.5
    predicted_weight = None
    direction = 0
    iterations = 0
    success = False
    img = cv2.imdecode(np.frombuffer(image_bytes, np.uint8), cv2.IMREAD_COLOR)
    init_model()
    if real_weight == 0:
        print("[ERROR] Реальный вес равен 0 — деление невозможно")
        return
    while min_confidence <= confidence <= max_confidence and confidence_step > 0.04 and iterations < max_iterations:
        try:
            results = model_bytes(img, conf=confidence, verbose=False, deterministic=False)
        except Exception as e:
            print(f"[ERROR] Ошибка предсказания: {e}")
            break
        predicted_weight = calculate_predicted_weight(results)
        error = abs(predicted_weight - real_weight) / real_weight

        # print(f"[DEBUG] Итерация {iterations + 1}: conf={confidence:.3f}, "
        #       f"pred_weight={predicted_weight:.2f}, error={error:.4f}, classes={class_list}")

        if error <= allowed_deviation:
            success = True
            break

        # Корректировка confidence
        if real_weight > predicted_weight:
            confidence = confidence + (-1) ** (real_weight > predicted_weight) * confidence_step
            if direction == 1:
                confidence_step -= confidence_step_step
            direction = -1
        else:
            confidence += confidence_step
            if direction == -1:
                confidence_step -= confidence_step_step
            direction = 1

        iterations += 1

    return {
        "objects": [
            {

                "class": model_bytes.names[int(box.cls)],
                "confidence": float(box.conf),
                "bbox": box.xyxy[0].tolist()
            }
            for box in results[0].boxes
        ],
        "success": success,
        "predicted_weight": predicted_weight,
        "real_weight": real_weight,
        "error": round(error, 4) if predicted_weight is not None else None,
        "confidence": round(confidence, 3),
    }


if __name__ == "__main__":
    try:
        print("READY", flush=True)  # Сигнал готовности

        while True:
            size_line = sys.stdin.readline()  # Чтение размера изображения
            if not size_line:  # Критически важная проверка!
                break

            try:
                size = int(size_line.strip())
            except ValueError:
                print(json.dumps({"error": "Invalid size header"}), flush=True)
                continue
            image_data = sys.stdin.buffer.read(size)
            sys.stdin.readline()  # Чтение завершающего \n
            result = process_image(image_data) # Пока без веса
            print(json.dumps(result), flush=True)

    except KeyboardInterrupt:
        sys.exit(0)
    except Exception as e:
        print(json.dumps({"error": f"System error: {str(e)}"}), flush=True)
        sys.exit(1)
