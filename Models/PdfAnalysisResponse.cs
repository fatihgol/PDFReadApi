namespace PDFReadApi.Models;

public class PdfAnalysisResponse
{
    public string FileName { get; set; } = string.Empty;
    public int TotalPages { get; set; }
    public List<PageContent> Pages { get; set; } = new();
    public List<TableElement> Tables { get; set; } = new();
    public List<ImageElement> Images { get; set; } = new();
    public PdfMetadata Metadata { get; set; } = new();
}

public class PageContent
{
    public int PageNumber { get; set; }
    public string Text { get; set; } = string.Empty;
    public List<TextElement> Elements { get; set; } = new();
}

public class TextElement
{
    public string Type { get; set; } = "text"; // "text", "table", "image"
    public string Content { get; set; } = string.Empty;
    public BoundingBox? BoundingBox { get; set; }
    public int? ReferenceId { get; set; } // Reference to table or image ID
}

public class TableElement
{
    public int Id { get; set; }
    public int PageNumber { get; set; }
    public List<List<string>> Rows { get; set; } = new();
    public int RowCount { get; set; }
    public int ColumnCount { get; set; }
    public BoundingBox? BoundingBox { get; set; }
}

public class ImageElement
{
    public int Id { get; set; }
    public int PageNumber { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public BoundingBox BoundingBox { get; set; } = new();
    public string? ImageType { get; set; }
}

public class BoundingBox
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}

public class PdfMetadata
{
    public string? Title { get; set; }
    public string? Author { get; set; }
    public string? Subject { get; set; }
    public string? Creator { get; set; }
    public string? Producer { get; set; }
    public DateTime? CreationDate { get; set; }
    public DateTime? ModificationDate { get; set; }
}
