# YMH219-ImageClassifier

ML.NET ile görüntü sınıflandırma yapan bir Windows Forms uygulaması.
Kullanıcı bir görüntü seçer; uygulama eğitilmiş modelle kategoriyi ve güven skorunu gösterir.

> **Öğrenci:**MERVEGÜL SALTIK — **No:** 260541314
> Ders: Nesne Tabanlı Programlama (YMH 219)

## Kullanılan teknolojiler
- C# / .NET 8, Windows Forms (Visual Studio 2022)
- NuGet: `Microsoft.ML`, `Microsoft.ML.ImageAnalytics`, `Microsoft.ML.Vision`, `SciSharp.TensorFlow.Redist`
- Transfer öğrenme: ResNet V2 50 (ML.NET ImageClassificationTrainer)

## Kurulum ve çalıştırma
1. Depoyu klonlayın, `ImageClassifier.csproj` dosyasını Visual Studio'da açın (x64).
2. NuGet paketleri otomatik geri yüklenir. İlk eğitimde önceden eğitilmiş ResNet ağırlıkları indirilir (internet gerekir).
3. Veri setini şu yapıda hazırlayın:
   ```
   veriSeti/
    roses/  *.jpg
     tulips/ *.jpg
   ```
4. Uygulamayı çalıştırın → **Modeli Eğit...** → `veriSeti` klasörünü seçin. Eğitim bitince `model.zip` oluşur ve otomatik yüklenir.
5. **Görüntü Seç...** ile bir görüntü seçin; tahmin ve güven skoru görünür.

## Temel özellikler
- Kodla model eğitimi (kategori sayısı klasör sayısından otomatik belirlenir, %80 eğitim / %20 test)
- Seçilen görüntünün PictureBox'ta gösterimi
- Tahmin edilen etiket + güven skoru + tüm sınıfların olasılık listesi
- Klasördeki tüm görüntüleri toplu tahmin ve sonuçları CSV'ye kaydetme
- Hata yönetimi: eksik model/görüntü, bozuk dosya, geçersiz veri seti

## Proje yapısı
| Dosya | Görev |
|---|---|
| `Models/` | ModelInput, ModelOutput, PredictionResult veri sınıfları |
| `Services/ModelTrainer.cs` | Model eğitimi ve kaydı |
| `Services/ImageClassifierService.cs` | Model yükleme ve tahmin |
| `MainForm.cs` | Arayüz |

## Eğitim ortamı ve veri seti
- Veri seti: kaggle üzerinden roses ve tulips verisetleri alındı kategori başına 200 görüntü kullanıldı
- Kategori sayısı: 2
- Ortam: i7-13620H 16gb ram, yaklaşık eğitim süresi: 3 dakika
- Test doğruluğu: (MicroAccuracy): %91,95

## Ekran görüntüleri
![Ana ekran](docs/ekran1.png)
![Tahmin sonucu](docs/ekran2.png)

## Bilinen sınırlamalar
- Yalnızca x64 Windows'ta çalışır (TensorFlow bağımlılığı).
- Küçük veri setinde doğruluk sınırlıdır; eğitim görüntüsüne benzemeyen girdilerde skorlar yanıltıcı olabilir.
- `model.zip` depoya eklenmez (.gitignore); uygulamadan yeniden eğitilir.

## VS Code ile açma
1. .NET 8 SDK ve VS Code + "C# Dev Kit" eklentisini kurun (Windows).
2. `YMH219-ImageClassifier.code-workspace` dosyasını VS Code ile açın (veya klasörü açın).
3. `F5` ile çalıştırın (önce otomatik derlenir). Terminalden: `dotnet run`.
