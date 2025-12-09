# PDF Read API

.NET 9 tabanlı, PDF dosyalarından metin, tablo ve resim çıkarma API'si.

## Özellikler

- 📄 PDF dosyalarından metin çıkarma
- 📊 Tablo tespiti ve çıkarma
- 🖼️ Resim tespiti ve konumlandırma
- 📍 Öğe konumlarını (bounding box) belirleme
- 📋 PDF metadata çıkarma
- 🔍 Sayfa bazında detaylı analiz
- 📦 JSON formatında yapılandırılmış yanıt

## Teknolojiler

- **.NET 9**: En son .NET framework
- **ASP.NET Core Web API**: RESTful API
- **UglyToad.PdfPig**: PDF işleme kütüphanesi
- **Swagger/OpenAPI**: API dokümantasyonu

## Kurulum

### Gereksinimler

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### Projeyi Çalıştırma

1. Repository'yi klonlayın:
```bash
git clone <repository-url>
cd PDFReadApi
```

2. Bağımlılıkları yükleyin:
```bash
dotnet restore
```

3. Uygulamayı çalıştırın:
```bash
dotnet run
```

4. API şu adreste çalışacaktır:
   - HTTP: `http://localhost:5000`
   - HTTPS: `https://localhost:5001`
   - Swagger UI: `https://localhost:5001/swagger`

## API Kullanımı

### Endpoint: PDF Analizi

**POST** `/api/pdf/analyze`

PDF dosyasını analiz eder ve içeriğini JSON formatında döner.

#### Request

- **Content-Type**: `multipart/form-data`
- **Body**: PDF dosyası (max 50 MB)

#### cURL Örneği

```bash
curl -X POST "https://localhost:5001/api/pdf/analyze" \
  -H "accept: application/json" \
  -H "Content-Type: multipart/form-data" \
  -F "file=@/path/to/your/document.pdf"
```

#### PowerShell Örneği

```powershell
$uri = "https://localhost:5001/api/pdf/analyze"
$filePath = "C:\path\to\your\document.pdf"
$response = Invoke-RestMethod -Uri $uri -Method Post -Form @{
    file = Get-Item -Path $filePath
}
$response | ConvertTo-Json -Depth 10
```

#### Response Yapısı

```json
{
  "fileName": "example.pdf",
  "totalPages": 5,
  "pages": [
    {
      "pageNumber": 1,
      "text": "Sayfa içeriği...",
      "elements": [
        {
          "type": "text",
          "content": "Normal metin içeriği",
          "boundingBox": {
            "x": 100.5,
            "y": 200.3,
            "width": 400.0,
            "height": 20.0
          }
        },
        {
          "type": "table",
          "content": "[Table 1]",
          "referenceId": 1,
          "boundingBox": {...}
        },
        {
          "type": "image",
          "content": "[Image 1]",
          "referenceId": 1,
          "boundingBox": {...}
        }
      ]
    }
  ],
  "tables": [
    {
      "id": 1,
      "pageNumber": 1,
      "rows": [
        ["Başlık 1", "Başlık 2", "Başlık 3"],
        ["Veri 1", "Veri 2", "Veri 3"]
      ],
      "rowCount": 2,
      "columnCount": 3,
      "boundingBox": {
        "x": 100.0,
        "y": 300.0,
        "width": 400.0,
        "height": 100.0
      }
    }
  ],
  "images": [
    {
      "id": 1,
      "pageNumber": 1,
      "width": 200.0,
      "height": 150.0,
      "boundingBox": {
        "x": 100.0,
        "y": 500.0,
        "width": 200.0,
        "height": 150.0
      },
      "imageType": null
    }
  ],
  "metadata": {
    "title": "Döküman Başlığı",
    "author": "Yazar",
    "subject": "Konu",
    "creator": "Oluşturan",
    "producer": "PDF Üretici",
    "creationDate": "2024-01-01T00:00:00",
    "modificationDate": "2024-01-02T00:00:00"
  }
}
```

### Diğer Endpoint'ler

#### Health Check

**GET** `/api/pdf/health`

API'nin sağlık durumunu kontrol eder.

```bash
curl -X GET "https://localhost:5001/api/pdf/health"
```

#### API Bilgisi

**GET** `/api/pdf/info`

API hakkında bilgi verir.

```bash
curl -X GET "https://localhost:5001/api/pdf/info"
```

## Response Alanları Açıklaması

### PdfAnalysisResponse

| Alan | Tip | Açıklama |
|------|-----|----------|
| `fileName` | string | PDF dosya adı |
| `totalPages` | int | Toplam sayfa sayısı |
| `pages` | array | Sayfa bazında içerik listesi |
| `tables` | array | Tespit edilen tüm tablolar |
| `images` | array | Tespit edilen tüm resimler |
| `metadata` | object | PDF metadata bilgisi |

### PageContent

| Alan | Tip | Açıklama |
|------|-----|----------|
| `pageNumber` | int | Sayfa numarası |
| `text` | string | Sayfadaki tüm metin |
| `elements` | array | Sayfa öğeleri (text, table, image) |

### TextElement

| Alan | Tip | Açıklama |
|------|-----|----------|
| `type` | string | Öğe tipi: "text", "table", veya "image" |
| `content` | string | Öğe içeriği veya referansı |
| `referenceId` | int? | Tablo veya resim ID'si (varsa) |
| `boundingBox` | object | Öğenin sayfadaki konumu |

### TableElement

| Alan | Tip | Açıklama |
|------|-----|----------|
| `id` | int | Tablo ID'si |
| `pageNumber` | int | Tablonun bulunduğu sayfa |
| `rows` | array | Tablo satırları (her satır bir hücre dizisi) |
| `rowCount` | int | Satır sayısı |
| `columnCount` | int | Sütun sayısı |
| `boundingBox` | object | Tablonun sayfadaki konumu |

### ImageElement

| Alan | Tip | Açıklama |
|------|-----|----------|
| `id` | int | Resim ID'si |
| `pageNumber` | int | Resmin bulunduğu sayfa |
| `width` | double | Resim genişliği |
| `height` | double | Resim yüksekliği |
| `boundingBox` | object | Resmin sayfadaki konumu |

### BoundingBox

| Alan | Tip | Açıklama |
|------|-----|----------|
| `x` | double | Sol üst köşe X koordinatı |
| `y` | double | Sol üst köşe Y koordinatı |
| `width` | double | Genişlik |
| `height` | double | Yükseklik |

## Hata Durumları

API şu HTTP durum kodlarını döndürür:

- **200 OK**: İşlem başarılı
- **400 Bad Request**: Geçersiz istek (dosya yok, yanlış format, boyut aşımı)
- **500 Internal Server Error**: Sunucu hatası

### Hata Yanıt Örneği

```json
{
  "error": "Only PDF files are allowed"
}
```

veya

```json
{
  "error": "An error occurred while processing the PDF",
  "details": "Error message details"
}
```

## Konfigürasyon

### Dosya Boyutu Limiti

Varsayılan olarak maksimum 50 MB boyutunda dosya kabul edilir. Bu limiti `Program.cs` dosyasından değiştirebilirsiniz:

```csharp
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 52428800; // 50 MB
});
```

## Geliştirme

### Proje Yapısı

```
PDFReadApi/
├── Controllers/
│   └── PdfController.cs          # API controller
├── Models/
│   └── PdfAnalysisResponse.cs    # Response modelleri
├── Services/
│   ├── IPdfAnalyzerService.cs    # Service interface
│   └── PdfAnalyzerService.cs     # PDF analiz servisi
├── Program.cs                     # Uygulama giriş noktası
├── PDFReadApi.csproj             # Proje dosyası
└── appsettings.json              # Konfigürasyon

```

### Test Etme

1. Swagger UI'ı kullanarak test edin: `https://localhost:5001/swagger`
2. Postman veya benzeri bir araç kullanın
3. cURL komutları ile test edin (yukarıdaki örneklere bakın)

## Docker (Opsiyonel)

### Dockerfile Oluşturma

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PDFReadApi.csproj", "./"]
RUN dotnet restore "PDFReadApi.csproj"
COPY . .
RUN dotnet build "PDFReadApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "PDFReadApi.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PDFReadApi.dll"]
```

### Docker ile Çalıştırma

```bash
docker build -t pdfreadapi .
docker run -d -p 5000:80 -p 5001:443 pdfreadapi
```

## Katkıda Bulunma

1. Fork edin
2. Feature branch oluşturun (`git checkout -b feature/amazing-feature`)
3. Değişikliklerinizi commit edin (`git commit -m 'Add amazing feature'`)
4. Branch'inizi push edin (`git push origin feature/amazing-feature`)
5. Pull Request oluşturun

## Lisans

Bu proje MIT lisansı altında lisanslanmıştır.

## İletişim

Sorularınız için issue açabilirsiniz.