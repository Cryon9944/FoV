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
        self.config_name = "config.json"
        self.config = self._load_config()
        self.file_locate = os.path.dirname(os.path.abspath(__file__))
        self._initialize_components()

    def _load_config(self):
        """Загрузка конфигурации"""
        with open(os.path.join(self.file_locate, self.config_name), 'r', encoding='utf-8') as f:
            return json.load(f)

    def _initialize_components(self):
        """Инициализация всех компонентов"""
        # Загрузка весов
        weights_path = os.path.join(self.file_locate, self.config['weights_filename'])
        with open(weights_path, 'r', encoding='utf-8') as f:
            self.WEIGHTS_DICT = json.load(f)
        # Загрузка модели
        model_path = os.path.join(
            os.path.dirname(os.path.abspath(__file__)),
            self.config['model_folder'],
            self.config['model_name']
        )
        self.model = YOLO(model_path)
        self.saved_model_name = self.config['model_name']
        self.LOG_FILENAME = self.config['log_settings']["filename"]
        # Очистка памяти GPU
        if torch.cuda.is_available():
            torch.cuda.empty_cache()

    def check_exmodel(self):
        """Перезагрузка если конфиг изменился"""
        new_config = self._load_config()

        # Проверяем, изменилась ли модель
        if new_config['model_name'] != self.saved_model_name:
            self.config = new_config
            self._initialize_components()  # Полная переинициализация





def read_binary_data():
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
            print("DEBUG: Incomplete header", file=sys.stderr)
            return None, None

        # Распаковываем данные (little endian)
        weight = struct.unpack('<f', header[0:4])[0]  # float (4 bytes)
        image_size = struct.unpack('<i', header[4:8])[0]  # int (4 bytes)

        print(f"DEBUG: Expected image size: {image_size} bytes", file=sys.stderr)

        # Проверяем размер изображения
        if image_size <= 0 or image_size > 50 * 1024 * 1024:  # 50MB max
            print(f"DEBUG: Invalid image size: {image_size}", file=sys.stderr)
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

        print(f"DEBUG: Read {len(image_data)} bytes of image data", file=sys.stderr)

        if len(image_data) != image_size:
            print(f"DEBUG: Incomplete image data. Expected {image_size}, got {len(image_data)}", file=sys.stderr)
            return None, None

        return image_data, weight

    except Exception as e:
        print(f"DEBUG: Error reading binary data: {str(e)}", file=sys.stderr)
        return None, None


def calculate_predicted_weight(results):
    boxes = results[0].boxes
    names = results[0].names
    class_ids = boxes.cls.int().tolist()

    total = 0
    for cls_id in class_ids:
        class_name = names.get(cls_id, None)
        if class_name is None:
            print(f"[WARN] Класс с ID {cls_id} не найден")
            continue
        weight = config_info.WEIGHTS_DICT[class_name]
        total += weight
    return total


def process_image(image_bytes, real_weight):
    config_info.check_exmodel()
    if not real_weight:
        results = config_info.model(image_bytes, verbose=False, deterministic=False)
        return {
            "objects": [
                {
                    "class": results.names[int(box.cls)],
                    "confidence": float(box.conf),
                    "bbox": box.xyxy[0].tolist()
                }
                for box in results[0].boxes
            ]
        }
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

    if real_weight == 0:
        print("[ERROR] Реальный вес равен 0 — деление невозможно")
        return
    while min_confidence <= confidence <= max_confidence and confidence_step > 0.04 and iterations < max_iterations:
        try:
            results = config_info.model(image_bytes, conf=confidence, verbose=False, deterministic=False)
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

                "class": results.names[int(box.cls)],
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


def main_loop():
    """Бесконечный цикл обработки"""

    # Отправляем сигнал готовности
    print("READY")
    print("DEBUG: Python processor started. Waiting for binary data...", file=sys.stderr)

    while True:
        try:
            # Читаем бинарные данные
            image_data, weight = read_binary_data()

            if image_data is None or weight is None:
                # Если данные некорректны, отправляем ошибку и продолжаем
                error_result = {"error": "Invalid binary data received"}
                print(json.dumps(error_result))
                continue

            # Обрабатываем данные
            result = process_image(image_data, weight)

            # Отправляем результат
            print(json.dumps(result))
            print("DEBUG: Result sent successfully", file=sys.stderr)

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
    config_info = AppState()
    try:
        main_loop()
    except KeyboardInterrupt:
        print("DEBUG: Python processor stopped by user", file=sys.stderr)
    except Exception as e:
        print(f"DEBUG: Critical error: {str(e)}", file=sys.stderr)
