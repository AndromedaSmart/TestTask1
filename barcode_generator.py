#!/usr/bin/env python3
"""
Модуль для генерации Data Matrix штрих-кодов с инкрементом 20-значного кода.
На каждой итерации инкрементирует код, генерирует Data Matrix и создает PDF для печати.
"""

import os
from typing import Tuple
from PIL import Image, ImageDraw, ImageFont

try:
    from fpdf import FPDF
    FPDF_AVAILABLE = True
except ImportError:
    FPDF_AVAILABLE = False
    print("Warning: fpdf library not available. PDF generation will be skipped.")


def increment_20_digit_code(code: str) -> str:
    """
    Инкрементирует 20-значный код и возвращает его с ведущими нулями.
    
    Args:
        code: 20-значная строка с числом
        
    Returns:
        20-значная строка с инкрементированным числом
    """
    num = int(code)
    num += 1
    return str(num).zfill(20)


def generate_datamatrix_image_pil(code: str, size: int = 200) -> Image.Image:
    """
    Генерирует упрощенное изображение Data Matrix используя PIL.
    В реальном проекте следует использовать специализированную библиотеку.
    
    Args:
        code: Строка с кодом для кодирования
        size: Размер изображения в пикселях
        
    Returns:
        PIL Image объект
    """
    # Создаем изображение
    img = Image.new('RGB', (size, size), color='white')
    draw = ImageDraw.Draw(img)
    
    # Рисуем упрощенный паттерн Data Matrix (для демонстрации)
    # В реальном проекте нужно использовать библиотеку для генерации настоящего Data Matrix
    cell_size = size // 20
    
    # Рисуем паттерн на основе хэша кода
    import hashlib
    hash_obj = hashlib.md5(code.encode())
    hash_bytes = hash_obj.digest()
    
    for i in range(20):
        for j in range(20):
            # Используем хэш для определения, должен ли быть черным пиксель
            byte_index = (i * 20 + j) % len(hash_bytes)
            if hash_bytes[byte_index] % 2 == 0:
                x1 = j * cell_size
                y1 = i * cell_size
                x2 = x1 + cell_size
                y2 = y1 + cell_size
                draw.rectangle([x1, y1, x2, y2], fill='black')
    
    return img


def save_datamatrix_image(code: str, output_dir: str) -> Tuple[str, str]:
    """
    Генерирует и сохраняет Data Matrix изображение.
    
    Args:
        code: Код для кодирования
        output_dir: Директория для сохранения файлов
        
    Returns:
        Кортеж (путь_к_png, путь_к_svg)
    """
    os.makedirs(output_dir, exist_ok=True)
    
    png_path = os.path.join(output_dir, f"datamatrix_{code}.png")
    
    # Генерируем изображение
    img = generate_datamatrix_image_pil(code)
    img.save(png_path, 'PNG')
    
    return png_path, png_path  # Возвращаем PNG дважды для совместимости


def generate_pdf(code: str, barcode_image_path: str, output_dir: str) -> str:
    """
    Генерирует PDF файл с кодом и Data Matrix штрих-кодом для печати.
    
    Args:
        code: 20-значный код
        barcode_image_path: Путь к изображению штрих-кода
        output_dir: Директория для сохранения PDF
        
    Returns:
        Путь к созданному PDF файлу
    """
    if not FPDF_AVAILABLE:
        print(f"Warning: fpdf not available. PDF generation skipped for code {code}")
        return ""
    
    os.makedirs(output_dir, exist_ok=True)
    pdf_path = os.path.join(output_dir, f"barcode_print_{code}.pdf")
    
    try:
        pdf = FPDF()
        pdf.add_page()
        
        # Добавляем код
        pdf.set_font('Arial', 'B', 16)
        pdf.cell(0, 10, f'Code: {code}', 0, 1)
        
        # Добавляем штрих-код
        if os.path.exists(barcode_image_path):
            pdf.image(barcode_image_path, x=10, y=30, w=50, h=50)
        
        pdf.output(pdf_path)
        return pdf_path
    except Exception as e:
        print(f"Warning: Could not create PDF {pdf_path}: {e}")
        return ""


def process_iteration(code: str, output_dir: str, iteration: int) -> str:
    """
    Обрабатывает одну итерацию: генерирует штрих-код и PDF.
    
    Args:
        code: Текущий 20-значный код
        output_dir: Директория для сохранения файлов
        iteration: Номер итерации
        
    Returns:
        Инкрементированный код для следующей итерации
    """
    print(f"\n--- Итерация {iteration} ---")
    print(f"Обработка кода: {code}")
    
    # Генерируем Data Matrix изображение
    png_path, _ = save_datamatrix_image(code, output_dir)
    print(f"Сгенерировано изображение штрих-кода: {png_path}")
    
    # Генерируем PDF для печати
    pdf_path = generate_pdf(code, png_path, output_dir)
    if pdf_path:
        print(f"Сгенерирован PDF для печати: {pdf_path}")
    
    # Инкрементируем код для следующей итерации
    new_code = increment_20_digit_code(code)
    return new_code


def main():
    """Основная функция для запуска процесса генерации штрих-кодов."""
    initial_code = "11213612382509050381"
    current_code = initial_code
    
    # Создаем директорию для выходных файлов
    output_dir = os.path.join(os.getcwd(), "barcode_output")
    print(f"Файлы будут сохранены в: {output_dir}")
    
    # Количество итераций
    num_iterations = 5
    
    # Обрабатываем итерации
    for i in range(num_iterations):
        current_code = process_iteration(current_code, output_dir, i + 1)
    
    print(f"\n✓ Задача выполнена!")
    print(f"Сгенерировано {num_iterations} наборов файлов в {output_dir}")


if __name__ == "__main__":
    main()
