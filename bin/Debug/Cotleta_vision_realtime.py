import os
import sys
import json
from datetime import datetime

import cv2
import numpy as np
import torch
from ultralytics import YOLO


model_dir = os.path.dirname(os.path.abspath(__file__))
CONFIG_NAME = "config.json"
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
TRANSLATE_FILE_NAME = tmp_config['translate_filename']
Translate_path = os.path.join(model_dir, TRANSLATE_FILE_NAME)
with open(Translate_path, encoding='utf8') as f:
    translate_dct = json.load(f)
saved_model = tmp_config['model_name']
MODEL_DIR = os.path.dirname(os.path.abspath(__file__))
model_bytes = YOLO(os.path.join(MODEL_DIR, MODEL_FOLDER, saved_model))# Предзагрузка модели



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

def process_image(image_bytes):
    img = cv2.imdecode(np.frombuffer(image_bytes, np.uint8), cv2.IMREAD_COLOR)
    init_model()
    results = model_bytes(img, verbose=False)
    return {
        "objects": [
            {
                "class": translate_dct.get(model_bytes.names[int(box.cls)], 'неизвестное блюдо'),
                # "class": model_bytes.names[int(box.cls)],
                "confidence": float(box.conf),
                "bbox": box.xyxy[0].tolist()
            }
            for box in results[0].boxes
        ]
    }


if __name__ == "__main__":
    try:
        print("READY", flush=True)  # Сигнал готовности

        while True:
            size_line = sys.stdin.readline() # Чтение размера изображения
            if not size_line:  # Критически важная проверка!
                break

            try:
                size = int(size_line.strip())
            except ValueError:
                print(json.dumps({"error": "Invalid size header"}), flush=True)
                continue
            image_data = sys.stdin.buffer.read(size)
            sys.stdin.readline()  # Чтение завершающего \n
            result = process_image(image_data)
            print(json.dumps(result), flush=True)

    except KeyboardInterrupt:
        sys.exit(0)
    except Exception as e:
        print(json.dumps({"error": f"System error: {str(e)}"}), flush=True)
        sys.exit(1)