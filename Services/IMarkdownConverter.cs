namespace MarkdownConverter.Services;

public interface IMarkdownConverter
{
    Task<string> ConvertTextToMarkdown(string text);
    Task<string> ConvertPdfToMarkdown(Stream pdfStream);
    Task<string> ConvertWordToMarkdown(Stream wordStream);
}
