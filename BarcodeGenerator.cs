using System;
using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Drawing.Processing;
using ZXing;
using ZXing.Common;
using ZXing.Datamatrix;
using ZXing.Datamatrix.Encoder;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace BarcodeGenerator
{
    /// <summary>
    /// Модуль для генерации Data Matrix штрих-кодов с инкрементом 20-значного кода.
    /// На каждой итерации инкрементирует код, генерирует Data Matrix и создает PDF для печати.
    /// </summary>
    public class BarcodeGenerator
    {
        private readonly string outputDir;

        public BarcodeGenerator(string outputDirectory = "barcode_output")
        {
            outputDir = outputDirectory;
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }
        }

        /// <summary>
        /// Инкрементирует 20-значный код и возвращает его с ведущими нулями.
        /// </summary>
        public string Increment20DigitCode(string code)
        {
            if (decimal.TryParse(code, out decimal num))
            {
                num++;
                string result = num.ToString("F0").PadLeft(20, '0');
                if (result.Length > 20)
                {
                    result = result.Substring(result.Length - 20);
                }
                return result;
            }
            throw new ArgumentException("Invalid 20-digit code format", nameof(code));
        }

        /// <summary>
        /// Генерирует Data Matrix изображение для заданного кода.
        /// </summary>
        public string GenerateDataMatrixImage(string code)
        {
            return CreateDataMatrixImage(code);
        }

        /// <summary>
        /// Создает корректное Data Matrix изображение с использованием ZXing.
        /// </summary>
        private string CreateDataMatrixImage(string code)
        {
            var writer = new DataMatrixWriter();
            var hints = new System.Collections.Generic.Dictionary<EncodeHintType, object>
            {
                { EncodeHintType.DATA_MATRIX_SHAPE, SymbolShapeHint.FORCE_SQUARE },
                { EncodeHintType.MARGIN, 0 }
            };

            BitMatrix matrix = writer.encode(code, BarcodeFormat.DATA_MATRIX, 0, 0, hints);

            int moduleSize = 8;
            int quietZoneModules = 4;
            int width = matrix.Width;
            int height = matrix.Height;

            int imageWidth = (width + (quietZoneModules * 2)) * moduleSize;
            int imageHeight = (height + (quietZoneModules * 2)) * moduleSize;

            using (var image = new Image<Rgba32>(imageWidth, imageHeight, Color.White))
            {
                image.Mutate(ctx =>
                {
                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            if (matrix[x, y])
                            {
                                int drawX = (x + quietZoneModules) * moduleSize;
                                int drawY = (y + quietZoneModules) * moduleSize;
                                var rect = new SixLabors.ImageSharp.Rectangle(drawX, drawY, moduleSize, moduleSize);
                                ctx.Fill(Color.Black, new SixLabors.ImageSharp.Drawing.RectangularPolygon(rect));
                            }
                        }
                    }
                });

                string imagePath = Path.Combine(outputDir, $"datamatrix_{code}.png");
                image.SaveAsPng(imagePath);
                return imagePath;
            }
        }

        /// <summary>
        /// Генерирует PDF файл с кодом и Data Matrix штрих-кодом для печати.
        /// </summary>
        public string GeneratePdf(string code, string barcodeImagePath)
        {
            try
            {
                string pdfPath = Path.Combine(outputDir, $"barcode_print_{code}.pdf");
                
                using (FileStream fs = new FileStream(pdfPath, FileMode.Create))
                {
                    Document document = new Document(PageSize.A4, 50, 50, 50, 50);
                    PdfWriter writer = PdfWriter.GetInstance(document, fs);
                    
                    document.Open();
                    
                    iTextSharp.text.Image? img = null;
                    if (File.Exists(barcodeImagePath))
                    {
                        img = iTextSharp.text.Image.GetInstance(barcodeImagePath);
                        img.ScaleToFit(200, 200);
                        img.Alignment = Element.ALIGN_CENTER;
                        document.Add(img);
                    }

                    iTextSharp.text.Font font = FontFactory.GetFont(FontFactory.HELVETICA, 18f);
                    Paragraph codeParagraph = new Paragraph(code, font)
                    {
                        Alignment = Element.ALIGN_CENTER,
                        SpacingBefore = 12f
                    };
                    document.Add(codeParagraph);
                    
                    document.Close();
                }
                
                return pdfPath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: невозможно создать PDF: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Обрабатывает одну итерацию: генерирует штрих-код и PDF.
        /// </summary>
        public string ProcessIteration(string code, int iteration)
        {
            Console.WriteLine($"\n--- Итерация {iteration} ---");
            Console.WriteLine($"Обработка кода: {code}");
            
            string imagePath = GenerateDataMatrixImage(code);
            Console.WriteLine($"Сгенерировано изображение штрих-кода: {imagePath}");
            
            string pdfPath = GeneratePdf(code, imagePath);
            if (!string.IsNullOrEmpty(pdfPath))
            {
                Console.WriteLine($"Сгенерирован PDF для печати: {pdfPath}");
            }
            
            return Increment20DigitCode(code);
        }

        /// <summary>
        /// Основная функция для запуска процесса генерации штрих-кодов.
        /// </summary>
        public void Run(int numIterations = 5, string initialCode = "11213612382509050381")
        {
            string currentCode = initialCode;
            Console.WriteLine($"Файлы будут сохранены в: {Path.GetFullPath(outputDir)}");
            
            for (int i = 0; i < numIterations; i++)
            {
                currentCode = ProcessIteration(currentCode, i + 1);
            }
            
            Console.WriteLine($"\n✓ Задача выполнена!");
            Console.WriteLine($"Сгенерировано {numIterations} наборов файлов в {outputDir}");
        }
    }
}

