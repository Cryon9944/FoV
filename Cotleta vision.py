import sys
from datetime import datetime
import cv2
import json
import numpy as np
from ultralytics import YOLO
import base64
import os
import time

model_bytes = None
saved_model = None

def write_to_log(prediction):
    model_dir = os.path.dirname(os.path.abspath(__file__))
    config_path = os.path.join(model_dir, "config.json")
    with open(config_path) as f:
        config = json.load(f)
    """Записывает результат обработки в лог-файл"""
    log_entry = {
        datetime.now().isoformat(): {
            "model_name": config['model_name'],
            "predict": prediction
        }
    }

    log_file = 'log.json'

    try:
        # Читаем существующие данные, если файл есть
        if os.path.exists(log_file):
            with open(log_file, 'r') as f:
                existing_data = json.load(f)
        else:
            existing_data = {}

        # Добавляем новую запись
        existing_data.update(log_entry)

        # Записываем обратно
        with open(log_file, 'w') as f:
            json.dump(existing_data, f, indent=2)

    except Exception as e:
        sys.stderr.write(f"DEBUG: Failed to write log: {e}\n")


def init_model():
    global model_bytes
    global saved_model
    model_dir = os.path.dirname(os.path.abspath(__file__))
    config_path = os.path.join(model_dir, "config.json")
    with open(config_path) as f:
        config = json.load(f)
    selected_model = config['model_name']
    if selected_model != saved_model:
        model_path = os.path.join(model_dir, "models", selected_model)
        model_bytes = YOLO(model_path)
        saved_model = selected_model
        
    return model_bytes


def process_image(image_bytes):
    try:
        start_time = time.time()
        img = cv2.imdecode(np.frombuffer(image_bytes, np.uint8), cv2.IMREAD_COLOR)
        if img is None:
            return {"error": "Failed to decode image"}

        model = init_model()

        # Обработка с таймаутом
        try:
            results = model(img, verbose=False)
        except Exception as e:
            return {"error": f"Model error: {str(e)}"}

        # Аннотирование
        annotated_img = results[0].plot()
        _, buffer = cv2.imencode('.jpg', annotated_img)
        img_base64 = base64.b64encode(buffer).decode('utf-8')

        # Сбор результатов
        detected_objects = []
        object_counts = {}  # Для подсчета количества объектов каждого класса
        for result in results:
            for box in result.boxes:
                detected_objects.append({
                    "class": model.names[int(box.cls)],
                    "confidence": float(box.conf),
                    "bbox": box.xyxy[0].tolist()
                })
                class_name = model.names[int(box.cls)]
                object_counts[class_name] = object_counts.get(class_name, 0) + 1

        prediction = None if not object_counts else object_counts

        # Записываем в лог
        write_to_log(prediction)
        processing_time = time.time() - start_time
        print(f"Processing time: {processing_time:.2f}s", file=sys.stderr)

        return {
            "image": img_base64,
            "objects": detected_objects
        }

    except Exception as e:
        return {"error": str(e)}


def read_exact(size):
    data = bytearray()
    while len(data) < size:
        remaining = size - len(data)
        data.extend(sys.stdin.buffer.read(remaining))
    return data


if __name__ == "__main__":
    print("READY", flush=True)

    while True:
        try:
            # Читаем размер изображения
            size_line = sys.stdin.readline()
            if not size_line:
                break

            try:
                size = int(size_line.strip())
            except ValueError:
                print(json.dumps({"error": "Invalid size header"}), flush=True)
                continue

            # Читаем данные изображения
            image_data = read_exact(size)

            # Читаем завершающий newline
            sys.stdin.readline()

            # Обрабатываем изображение
            result = process_image(image_data)

            # Отправляем результат
            print(json.dumps(result), flush=True)

        except KeyboardInterrupt:
            break
        except Exception as e:
            print(json.dumps({"error": f"System error: {str(e)}"}), flush=True)
            break