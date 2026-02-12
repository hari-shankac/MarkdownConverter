using System.Text;
using System.Text.RegularExpressions;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace MarkdownConverter.Services;

public class MarkdownConverterService : IMarkdownConverter
{
    public Task<string> ConvertTextToMarkdown(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(string.Empty);

        var markdown = new StringBuilder();
        var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        
        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            
            // Skip empty lines
            if (string.IsNullOrWhiteSpace(trimmedLine))
            {
                markdown.AppendLine();
                continue;
            }
            
            // Detect headings (lines that are all caps or end with colon)
            if (trimmedLine.Length > 3 && trimmedLine == trimmedLine.ToUpper() && 
                !trimmedLine.All(c => char.IsPunctuation(c) || char.IsWhiteSpace(c)))
            {
                markdown.AppendLine($"## {trimmedLine}");
            }
            else if (trimmedLine.EndsWith(":") && trimmedLine.Length < 100)
            {
                markdown.AppendLine($"### {trimmedLine.TrimEnd(':')}");
            }
            // Detect list items (lines starting with -, *, •, or numbers)
            else if (Regex.IsMatch(trimmedLine, @"^[-*•]\s+"))
            {
                markdown.AppendLine(trimmedLine);
            }
            else if (Regex.IsMatch(trimmedLine, @"^\d+[\.)]\s+"))
            {
                markdown.AppendLine(trimmedLine);
            }
            // Regular paragraph
            else
            {
                markdown.AppendLine(trimmedLine);
            }
        }
        
        return Task.FromResult(markdown.ToString());
    }

    public async Task<string> ConvertPdfToMarkdown(Stream pdfStream)
    {
        var markdown = new StringBuilder();
        
        try
        {
            using var pdfReader = new PdfReader(pdfStream);
            using var pdfDocument = new PdfDocument(pdfReader);
            
            for (int i = 1; i <= pdfDocument.GetNumberOfPages(); i++)
            {
                var page = pdfDocument.GetPage(i);
                var strategy = new SimpleTextExtractionStrategy();
                var text = PdfTextExtractor.GetTextFromPage(page, strategy);
                
                if (i > 1)
                    markdown.AppendLine("\n---\n"); // Page separator
                
                // Convert extracted text to markdown
                var pageMarkdown = await ConvertTextToMarkdown(text);
                markdown.AppendLine(pageMarkdown);
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error converting PDF to Markdown: {ex.Message}", ex);
        }
        
        return markdown.ToString();
    }

    public async Task<string> ConvertWordToMarkdown(Stream wordStream)
    {
        var markdown = new StringBuilder();
        
        try
        {
            using var wordDocument = WordprocessingDocument.Open(wordStream, false);
            var body = wordDocument.MainDocumentPart?.Document.Body;
            
            if (body == null)
                return string.Empty;
            
            foreach (var element in body.Elements())
            {
                if (element is Paragraph paragraph)
                {
                    var paragraphMarkdown = ProcessParagraph(paragraph);
                    if (!string.IsNullOrWhiteSpace(paragraphMarkdown))
                        markdown.AppendLine(paragraphMarkdown);
                }
                else if (element is Table table)
                {
                    var tableMarkdown = ProcessTable(table);
                    markdown.AppendLine(tableMarkdown);
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error converting Word document to Markdown: {ex.Message}", ex);
        }
        
        return markdown.ToString();
    }

    private string ProcessParagraph(Paragraph paragraph)
    {
        var text = paragraph.InnerText;
        
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;
        
        // Check for heading styles
        var styleId = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
        
        if (!string.IsNullOrEmpty(styleId))
        {
            if (styleId.StartsWith("Heading1") || styleId == "Title")
                return $"# {text}";
            else if (styleId.StartsWith("Heading2"))
                return $"## {text}";
            else if (styleId.StartsWith("Heading3"))
                return $"### {text}";
            else if (styleId.StartsWith("Heading4"))
                return $"#### {text}";
            else if (styleId.StartsWith("Heading5"))
                return $"##### {text}";
            else if (styleId.StartsWith("Heading6"))
                return $"###### {text}";
        }
        
        // Check for bold/italic formatting
        var formattedText = new StringBuilder();
        foreach (var run in paragraph.Elements<Run>())
        {
            var runText = run.InnerText;
            var isBold = run.RunProperties?.Bold != null;
            var isItalic = run.RunProperties?.Italic != null;
            
            if (isBold && isItalic)
                formattedText.Append($"***{runText}***");
            else if (isBold)
                formattedText.Append($"**{runText}**");
            else if (isItalic)
                formattedText.Append($"*{runText}*");
            else
                formattedText.Append(runText);
        }
        
        return formattedText.Length > 0 ? formattedText.ToString() : text;
    }

    private string ProcessTable(Table table)
    {
        var markdown = new StringBuilder();
        var rows = table.Elements<TableRow>().ToList();
        
        if (rows.Count == 0)
            return string.Empty;
        
        // Process header row
        var headerRow = rows[0];
        var headers = headerRow.Elements<TableCell>().Select(c => c.InnerText.Trim()).ToList();
        
        markdown.AppendLine("| " + string.Join(" | ", headers) + " |");
        markdown.AppendLine("| " + string.Join(" | ", headers.Select(_ => "---")) + " |");
        
        // Process data rows
        for (int i = 1; i < rows.Count; i++)
        {
            var cells = rows[i].Elements<TableCell>().Select(c => c.InnerText.Trim()).ToList();
            markdown.AppendLine("| " + string.Join(" | ", cells) + " |");
        }
        
        return markdown.ToString();
    }
}
