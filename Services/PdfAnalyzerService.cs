using PDFReadApi.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace PDFReadApi.Services;

public class PdfAnalyzerService : IPdfAnalyzerService
{
    public async Task<PdfAnalysisResponse> AnalyzePdfAsync(Stream pdfStream, string fileName)
    {
        return await Task.Run(() =>
        {
            var response = new PdfAnalysisResponse
            {
                FileName = fileName
            };

            using var document = PdfDocument.Open(pdfStream);

            response.TotalPages = document.NumberOfPages;
            response.Metadata = ExtractMetadata(document);

            int tableIdCounter = 0;
            int imageIdCounter = 0;

            foreach (var page in document.GetPages())
            {
                var pageContent = new PageContent
                {
                    PageNumber = page.Number
                };

                // Extract images from the page
                var pageImages = ExtractImages(page, page.Number, ref imageIdCounter);
                response.Images.AddRange(pageImages);

                // Extract text with word-level analysis
                var words = NearestNeighbourWordExtractor.Instance.GetWords(page.Letters);
                var text = string.Join(" ", words.Select(w => w.Text));
                pageContent.Text = text;

                // Detect tables based on text positioning
                var pageTables = DetectTables(page, ref tableIdCounter);
                response.Tables.AddRange(pageTables);

                // Create text elements with references to tables and images
                var elements = CreateTextElements(page, pageTables, pageImages);
                pageContent.Elements = elements;

                response.Pages.Add(pageContent);
            }

            return response;
        });
    }

    private PdfMetadata ExtractMetadata(PdfDocument document)
    {
        var info = document.Information;
        var metadata = new PdfMetadata
        {
            Title = info.Title,
            Author = info.Author,
            Subject = info.Subject,
            Creator = info.Creator,
            Producer = info.Producer
        };

        if (info.CreationDate != null)
        {
            try
            {
                metadata.CreationDate = DateTime.Parse(info.CreationDate);
            }
            catch
            {
                // Ignore parsing errors
            }
        }

        if (info.ModifiedDate != null)
        {
            try
            {
                metadata.ModificationDate = DateTime.Parse(info.ModifiedDate);
            }
            catch
            {
                // Ignore parsing errors
            }
        }

        return metadata;
    }

    private List<ImageElement> ExtractImages(Page page, int pageNumber, ref int imageIdCounter)
    {
        var imageElements = new List<ImageElement>();

        try
        {
            var images = page.GetImages();

            foreach (var image in images)
            {
                imageIdCounter++;
                var imageElement = new ImageElement
                {
                    Id = imageIdCounter,
                    PageNumber = pageNumber,
                    Width = image.Bounds.Width,
                    Height = image.Bounds.Height,
                    BoundingBox = new BoundingBox
                    {
                        X = image.Bounds.Left,
                        Y = image.Bounds.Bottom,
                        Width = image.Bounds.Width,
                        Height = image.Bounds.Height
                    }
                };

                imageElements.Add(imageElement);
            }
        }
        catch (Exception ex)
        {
            // Log error but continue processing
            Console.WriteLine($"Error extracting images from page {pageNumber}: {ex.Message}");
        }

        return imageElements;
    }

    private List<TableElement> DetectTables(Page page, ref int tableIdCounter)
    {
        var tables = new List<TableElement>();

        try
        {
            var words = NearestNeighbourWordExtractor.Instance.GetWords(page.Letters);

            // Group words by their vertical position (rows)
            var rows = words
                .GroupBy(w => Math.Round(w.BoundingBox.Bottom, 1))
                .OrderByDescending(g => g.Key)
                .ToList();

            // Detect table-like structures based on alignment and spacing
            var potentialTableRows = new List<List<string>>();
            var currentTable = new List<List<string>>();
            double lastY = double.MaxValue;
            const double rowSpacingThreshold = 20.0;

            foreach (var row in rows)
            {
                var rowWords = row.OrderBy(w => w.BoundingBox.Left).ToList();
                var currentY = row.Key;

                // Check if this row might be part of a table (has multiple aligned columns)
                if (rowWords.Count >= 2)
                {
                    var cells = new List<string>();
                    var columnPositions = new List<double>();

                    foreach (var word in rowWords)
                    {
                        cells.Add(word.Text);
                        columnPositions.Add(word.BoundingBox.Left);
                    }

                    // Check vertical spacing consistency
                    if (lastY == double.MaxValue || Math.Abs(lastY - currentY) < rowSpacingThreshold)
                    {
                        currentTable.Add(cells);
                    }
                    else if (currentTable.Count >= 3) // Minimum 3 rows to be considered a table
                    {
                        // Check if columns are aligned
                        if (IsTableLike(currentTable))
                        {
                            potentialTableRows.Add(currentTable.SelectMany(r => r).ToList());

                            tableIdCounter++;
                            tables.Add(new TableElement
                            {
                                Id = tableIdCounter,
                                PageNumber = page.Number,
                                Rows = currentTable,
                                RowCount = currentTable.Count,
                                ColumnCount = currentTable.Max(r => r.Count),
                                BoundingBox = CalculateTableBoundingBox(currentTable, rowWords)
                            });
                        }
                        currentTable = new List<List<string>> { cells };
                    }
                    else
                    {
                        currentTable = new List<List<string>> { cells };
                    }

                    lastY = currentY;
                }
                else if (currentTable.Count >= 3)
                {
                    // End of potential table
                    if (IsTableLike(currentTable))
                    {
                        tableIdCounter++;
                        tables.Add(new TableElement
                        {
                            Id = tableIdCounter,
                            PageNumber = page.Number,
                            Rows = currentTable,
                            RowCount = currentTable.Count,
                            ColumnCount = currentTable.Max(r => r.Count),
                            BoundingBox = new BoundingBox()
                        });
                    }
                    currentTable = new List<List<string>>();
                    lastY = double.MaxValue;
                }
            }

            // Check last table
            if (currentTable.Count >= 3 && IsTableLike(currentTable))
            {
                tableIdCounter++;
                tables.Add(new TableElement
                {
                    Id = tableIdCounter,
                    PageNumber = page.Number,
                    Rows = currentTable,
                    RowCount = currentTable.Count,
                    ColumnCount = currentTable.Max(r => r.Count),
                    BoundingBox = new BoundingBox()
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error detecting tables on page {page.Number}: {ex.Message}");
        }

        return tables;
    }

    private bool IsTableLike(List<List<string>> rows)
    {
        if (rows.Count < 3) return false;

        // Check if rows have similar column counts
        var columnCounts = rows.Select(r => r.Count).ToList();
        var avgColumns = columnCounts.Average();
        var variance = columnCounts.Select(c => Math.Abs(c - avgColumns)).Average();

        // If variance is low, it's likely a table
        return variance < 2.0 && avgColumns >= 2;
    }

    private BoundingBox? CalculateTableBoundingBox(List<List<string>> table, List<Word> pageWords)
    {
        try
        {
            var tableWords = table.SelectMany(r => r).ToHashSet();
            var matchingWords = pageWords.Where(w => tableWords.Contains(w.Text)).ToList();

            if (matchingWords.Any())
            {
                return new BoundingBox
                {
                    X = matchingWords.Min(w => w.BoundingBox.Left),
                    Y = matchingWords.Min(w => w.BoundingBox.Bottom),
                    Width = matchingWords.Max(w => w.BoundingBox.Right) - matchingWords.Min(w => w.BoundingBox.Left),
                    Height = matchingWords.Max(w => w.BoundingBox.Top) - matchingWords.Min(w => w.BoundingBox.Bottom)
                };
            }
        }
        catch
        {
            // Return null if calculation fails
        }

        return null;
    }

    private List<TextElement> CreateTextElements(Page page, List<TableElement> pageTables, List<ImageElement> pageImages)
    {
        var elements = new List<TextElement>();

        try
        {
            var words = NearestNeighbourWordExtractor.Instance.GetWords(page.Letters);

            // Group words into lines/paragraphs
            var lines = words
                .GroupBy(w => Math.Round(w.BoundingBox.Bottom, 1))
                .OrderByDescending(g => g.Key)
                .ToList();

            foreach (var line in lines)
            {
                var lineWords = line.OrderBy(w => w.BoundingBox.Left).ToList();
                var lineText = string.Join(" ", lineWords.Select(w => w.Text));

                // Check if this text is part of a table
                var containingTable = pageTables.FirstOrDefault(t =>
                    t.Rows.Any(r => r.Any(c => lineText.Contains(c))));

                if (containingTable != null)
                {
                    // Add reference to table
                    elements.Add(new TextElement
                    {
                        Type = "table",
                        Content = $"[Table {containingTable.Id}]",
                        ReferenceId = containingTable.Id,
                        BoundingBox = containingTable.BoundingBox
                    });
                }
                else
                {
                    // Regular text
                    var firstWord = lineWords.FirstOrDefault();
                    elements.Add(new TextElement
                    {
                        Type = "text",
                        Content = lineText,
                        BoundingBox = firstWord != null ? new BoundingBox
                        {
                            X = lineWords.Min(w => w.BoundingBox.Left),
                            Y = lineWords.Min(w => w.BoundingBox.Bottom),
                            Width = lineWords.Max(w => w.BoundingBox.Right) - lineWords.Min(w => w.BoundingBox.Left),
                            Height = lineWords.Max(w => w.BoundingBox.Top) - lineWords.Min(w => w.BoundingBox.Bottom)
                        } : null
                    });
                }
            }

            // Add image references
            foreach (var image in pageImages)
            {
                elements.Add(new TextElement
                {
                    Type = "image",
                    Content = $"[Image {image.Id}]",
                    ReferenceId = image.Id,
                    BoundingBox = image.BoundingBox
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating text elements for page {page.Number}: {ex.Message}");
        }

        return elements;
    }
}
