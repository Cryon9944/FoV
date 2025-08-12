import sys
import cv2
import json
import numpy as np
from ultralytics import YOLO
import base64
import os
from datetime import datetime

def read_full_stdin():
    return sys.stdin.buffer.read()

def write_to_log(model_name, prediction):
    """Записывает результат обработки в лог-файл"""
    log_entry = {
        datetime.now().isoformat(): {
            "model_name": model_name,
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

def main():
    try:
        with open('config.json', 'r') as f:
            config = json.load(f)
            model_path = config['model_name']
    except Exception as e:
        print(json.dumps({"error": str(e)}))
        sys.stderr.write(f"DEBUG: {e}\n")
        return
        
    try:
        sys.stdout = sys.stderr  # Перенаправляем вывод YOLO в stderr
        image_data = read_full_stdin()
        if not image_data:
            print(json.dumps({"error": "No image data received"}))
            return

        nparr = np.frombuffer(image_data, np.uint8)
        img = cv2.imdecode(nparr, cv2.IMREAD_COLOR)
        if img is None:
            print(json.dumps({"error": "Failed to decode image"}))
            return

        # Загружаем модель
        model = YOLO(os.path.join(os.path.dirname(__file__), "models", model_path))
        results = model(img, verbose=False)

        # Обрабатываем результаты
        annotated_img = results[0].plot()
        _, buffer = cv2.imencode('.jpg', annotated_img)
        img_base64 = base64.b64encode(buffer).decode('utf-8')

        # Собираем обнаруженные объекты
        detected_objects = []
        object_counts = {}  # Для подсчета количества объектов каждого класса
        
        for result in results:
            for box in result.boxes:
                class_name = model.names[int(box.cls)]
                detected_objects.append({
                    "class": class_name,
                    "confidence": float(box.conf),
                    "bbox": box.xyxy[0].tolist()
                })
                # Считаем количество объектов каждого класса
                object_counts[class_name] = object_counts.get(class_name, 0) + 1

        # Формируем прогноз для лога
        prediction = None if not object_counts else object_counts
        
        # Записываем в лог
        write_to_log(config['model_name'], prediction)

        # Возвращаем результат
        sys.stdout = sys.__stdout__  # Восстанавливаем stdout
        print(json.dumps({
            "objects": detected_objects,
            "image": img_base64
        }))

    except Exception as e:
        print(json.dumps({"error": str(e)}))
        sys.stderr.write(f"DEBUG: {e})\n")
    finally:
        sys.stdout = sys.__stdout__

if __name__ == "__main__":
    main()