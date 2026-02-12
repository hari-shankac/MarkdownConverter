using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MarkdownConverter.Services;

namespace MarkdownConverter.Pages;

public class IndexModel : PageModel
{
    private readonly IMarkdownConverter _converter;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(IMarkdownConverter converter, ILogger<IndexModel> logger)
    {
        _converter = converter;
        _logger = logger;
    }

    [BindProperty]
    public string InputText { get; set; } = string.Empty;

    [BindProperty]
    public IFormFile? UploadedFile { get; set; }

    public string MarkdownOutput { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public bool ShowOutput { get; set; } = false;

    public void OnGet()
    {
        // No need to restore from TempData
    }

    public async Task<IActionResult> OnPostConvertTextAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(InputText))
            {
                ErrorMessage = "Please enter some text to convert.";
                return Page();
            }

            MarkdownOutput = await _converter.ConvertTextToMarkdown(InputText);
            ShowOutput = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting text to markdown");
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostConvertFileAsync()
    {
        try
        {
            if (UploadedFile == null || UploadedFile.Length == 0)
            {
                ErrorMessage = "Please select a file to convert.";
                return Page();
            }

            var fileExtension = Path.GetExtension(UploadedFile.FileName).ToLowerInvariant();

            using var stream = UploadedFile.OpenReadStream();

            switch (fileExtension)
            {
                case ".pdf":
                    MarkdownOutput = await _converter.ConvertPdfToMarkdown(stream);
                    break;
                case ".docx":
                    MarkdownOutput = await _converter.ConvertWordToMarkdown(stream);
                    break;
                case ".doc":
                    ErrorMessage = "Legacy .doc files are not supported. Please convert to .docx first.";
                    return Page();
                default:
                    ErrorMessage = $"Unsupported file type: {fileExtension}. Supported types: .pdf, .docx";
                    return Page();
            }

            ShowOutput = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting file to markdown");
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public IActionResult OnPostDownloadMarkdown(string markdownContent)
    {
        if (string.IsNullOrWhiteSpace(markdownContent))
        {
            ErrorMessage = "No markdown content available to download.";
            return RedirectToPage();
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(markdownContent);
        return File(bytes, "text/markdown", "converted.md");
    }
}
