import sys
import cv2
import json
import numpy as np
from ultralytics import YOLO
import base64
import os
import time

_model = None

def init_model():
    global _model
    if _model is None:
        model_dir = os.path.dirname(os.path.abspath(__file__))
        config_path = os.path.join(model_dir, "config.json")
        with open(config_path) as f:
            config = json.load(f)
        model_path = os.path.join(model_dir, "models", config['model_name'])
        _model = YOLO(model_path)
    return _model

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
        for result in results:
            for box in result.boxes:
                detected_objects.append({
                    "class": model.names[int(box.cls)],
                    "confidence": float(box.conf),
                    "bbox": box.xyxy[0].tolist()
                })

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