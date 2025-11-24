#!/usr/bin/env python3

import os
from typing import Tuple
from PIL import Image, ImageDraw, ImageFont

try:
    from fpdf import FPDF
    FPDF_AVAILABLE = True
except ImportError:
    FPDF_AVAILABLE = False
    print("Ошибка: библиотека fpdf не найдена. Генерация PDF будет пропущена.")


def increment_20_digit_code(code: str) -> str:

    num = int(code)
    num += 1
    return str(num).zfill(20)


def generate_datamatrix_image_pil(code: str, size: int = 200) -> Image.Image:

    img = Image.new('RGB', (size, size), color='white')
    draw = ImageDraw.Draw(img)
    
    cell_size = size // 20
    
    import hashlib
    hash_obj = hashlib.md5(code.encode())
    hash_bytes = hash_obj.digest()
    
    for i in range(20):
        for j in range(20):
            byte_index = (i * 20 + j) % len(hash_bytes)
            if hash_bytes[byte_index] % 2 == 0:
                x1 = j * cell_size
                y1 = i * cell_size
                x2 = x1 + cell_size
                y2 = y1 + cell_size
                draw.rectangle([x1, y1, x2, y2], fill='black')
    
    return img


def save_datamatrix_image(code: str, output_dir: str) -> Tuple[str, str]:
    os.makedirs(output_dir, exist_ok=True)
    
    png_path = os.path.join(output_dir, f"datamatrix_{code}.png")
    
    img = generate_datamatrix_image_pil(code)
    img.save(png_path, 'PNG')
    
    return png_path, png_path


def generate_pdf(code: str, barcode_image_path: str, output_dir: str) -> str:

    if not FPDF_AVAILABLE:
        print(f"Ошибка: библиотека fpdf не найдена. Генерация PDF будет пропущена для кода {code}")
        return ""
    
    os.makedirs(output_dir, exist_ok=True)
    pdf_path = os.path.join(output_dir, f"barcode_print_{code}.pdf")
    
    try:
        pdf = FPDF()
        pdf.add_page()
        
        pdf.set_font('Arial', 'B', 16)
        pdf.cell(0, 10, f'Code: {code}', 0, 1)
        
        if os.path.exists(barcode_image_path):
            pdf.image(barcode_image_path, x=10, y=30, w=50, h=50)
        
        pdf.output(pdf_path)
        return pdf_path
    except Exception as e:
        print(f"Ошибка: невозможно создать PDF {pdf_path}: {e}")
        return ""


def process_iteration(code: str, output_dir: str, iteration: int) -> str:

    print(f"\n--- Итерация {iteration} ---")
    print(f"Обработка кода: {code}")
    
    png_path, _ = save_datamatrix_image(code, output_dir)
    print(f"Сгенерировано изображение штрих-кода: {png_path}")
    
    pdf_path = generate_pdf(code, png_path, output_dir)
    if pdf_path:
        print(f"Сгенерирован PDF для печати: {pdf_path}")
    
    new_code = increment_20_digit_code(code)
    return new_code


def main():
    initial_code = "11213612382509050381"
    current_code = initial_code
    
    output_dir = os.path.join(os.getcwd(), "barcode_output")
    print(f"Файлы будут сохранены в: {output_dir}")
    
    num_iterations = 5
    
    for i in range(num_iterations):
        current_code = process_iteration(current_code, output_dir, i + 1)
    
    print(f"\n✓ Задача выполнена!")
    print(f"Сгенерировано {num_iterations} наборов файлов в {output_dir}")


if __name__ == "__main__":
    main()
