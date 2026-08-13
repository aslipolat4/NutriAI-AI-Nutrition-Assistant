using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using NutriAI.API.Models;
using System;
using System.IO;
using System.Text;
using PDFtoImage;
using SkiaSharp;

namespace NutriAI.API.Services
{
    public class PdfService
    {
        private const int ChunkSize = 1024;
        private const int ChunkOverlap = 200;
        private const int MinPageTextLength = 20; 

        private readonly CloudAiService _cloudAiService;

        public PdfService(CloudAiService cloudAiService)
        {
            _cloudAiService = cloudAiService;
        }

        public string ReadPdfText(string pdfPath)
        {
            if (!File.Exists(pdfPath))
                return "Hata: Belirtilen makale dosyası bulunamadı.";

            StringBuilder textBuilder = new StringBuilder();

            try
            {
                using (PdfReader pdfReader = new PdfReader(pdfPath))
                using (PdfDocument pdfDocument = new PdfDocument(pdfReader))
                {
                    for (int page = 1; page <= pdfDocument.GetNumberOfPages(); page++)
                    {
                        string pageText = PdfTextExtractor.GetTextFromPage(pdfDocument.GetPage(page));
                        textBuilder.AppendLine(pageText);
                    }
                }
            }
            catch (Exception ex)
            {
                return $"PDF okunurken bir hata oluştu: {ex.Message}";
            }

            return textBuilder.ToString();
        }

    
        private async Task<List<(int PageNumber, string Text)>> ReadPdfPagesAsync(string pdfPath)
        {
            var pages = new List<(int, string)>();
            int pageCount;

            using (PdfReader pdfReader = new PdfReader(pdfPath))
            using (PdfDocument pdfDocument = new PdfDocument(pdfReader))
            {
                pageCount = pdfDocument.GetNumberOfPages();

                for (int page = 1; page <= pageCount; page++)
                {
                    string pageText = PdfTextExtractor.GetTextFromPage(pdfDocument.GetPage(page));
                    pageText = System.Text.RegularExpressions.Regex.Replace(pageText, @"\s+", " ").Trim();
                    pages.Add((page, pageText));
                }
            }

            var pdfBytes = await File.ReadAllBytesAsync(pdfPath);

            for (int i = 0; i < pages.Count; i++)
            {
                var (pageNumber, text) = pages[i];

                if (text.Length >= MinPageTextLength)
                    continue; 

                try
                {
                    Console.WriteLine($"Sayfa {pageNumber}: metin yetersiz, OCR deneniyor...");

                    using SKBitmap bitmap = Conversion.ToImage(pdfBytes, page: pageNumber - 1);
                    using SKImage image = SKImage.FromBitmap(bitmap);
                    using SKData imageData = image.Encode(SKEncodedImageFormat.Png, 90);

                    string ocrText = await _cloudAiService.ExtractTextFromImageAsync(imageData.ToArray());
                    ocrText = System.Text.RegularExpressions.Regex.Replace(ocrText, @"\s+", " ").Trim();

                    pages[i] = (pageNumber, ocrText);

                    Console.WriteLine($"Sayfa {pageNumber}: OCR ile {ocrText.Length} karakter çıkarıldı.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Sayfa {pageNumber} OCR hatası: {ex.Message}");
                    
                }
            }

            return pages;
        }

        public async Task<List<DocumentChunk>> ExtractChunksAsync(string pdfPath, string fileName)
        {
            if (!File.Exists(pdfPath))
                throw new Exception("Hata: Belirtilen makale dosyası bulunamadı.");

            List<(int PageNumber, string Text)> pages;
            try
            {
                pages = await ReadPdfPagesAsync(pdfPath);
            }
            catch (Exception ex)
            {
                throw new Exception($"PDF okunurken bir hata oluştu: {ex.Message}");
            }

            var fullTextBuilder = new StringBuilder();
            var pageOffsets = new List<(int Offset, int PageNumber)>();

            foreach (var (pageNumber, text) in pages)
            {
                if (string.IsNullOrWhiteSpace(text)) continue;

                pageOffsets.Add((fullTextBuilder.Length, pageNumber));
                fullTextBuilder.Append(text);
                fullTextBuilder.Append(' ');
            }

            string fullText = fullTextBuilder.ToString().Trim();

            var chunks = new List<DocumentChunk>();
            int start = 0;

            while (start < fullText.Length)
            {
                int end = Math.Min(start + ChunkSize, fullText.Length);

                if (end < fullText.Length)
                {
                    int lastSpace = fullText.LastIndexOf(' ', end, ChunkSize);
                    if (lastSpace > start)
                        end = lastSpace;
                }

                string chunkText = fullText.Substring(start, end - start).Trim();
                int pageNumber = GetPageForOffset(pageOffsets, start);

                chunks.Add(new DocumentChunk
                {
                    SourceFile = fileName,
                    Content = chunkText,
                    PageNumber = pageNumber
                });

                if (end >= fullText.Length)
                    break;

                start = end - ChunkOverlap;
                if (start < 0) start = 0;
            }

            return chunks;
        }

        private int GetPageForOffset(List<(int Offset, int PageNumber)> pageOffsets, int position)
        {
            int result = pageOffsets.Count > 0 ? pageOffsets[0].PageNumber : 1;

            foreach (var (offset, pageNumber) in pageOffsets)
            {
                if (offset <= position)
                    result = pageNumber;
                else
                    break;
            }

            return result;
        }
    }
}