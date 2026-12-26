# Hamming SEC-DED Code Simulator — Bilgisayar Mimarisi Projesi

![C#](https://img.shields.io/badge/C%23-13.0-239120?logo=csharp&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-10.0%20WinForms-512BD4?logo=dotnet&logoColor=white)
![Ders](https://img.shields.io/badge/Ders-BLM230%20Bilgisayar%20Mimarisi-0ea5e9)
![Algoritma](https://img.shields.io/badge/ECC-Hamming%20SEC--DED-16a34a)

**Hamming SEC-DED Code Simulator**, bellekte saklanan ikili (binary) veriler üzerinde oluşabilecek bit bozulmalarını simüle eden, **Standart Hamming SEC** (*Single Error Correction*) ve **Genişletilmiş Hamming SEC-DED** (*Single Error Correction, Double Error Detection*) mimarilerini görsel olarak modelleyen masaüstü bir C# / Windows Forms uygulamasıdır.

---

## Öne Çıkan Özellikler

- **Esnek Veri Uzunluğu Kodlama:** İstenilen uzunluktaki ikili (`0` ve `1`) giriş verisi için gerekli parite bit sayısını ($k$) dinamik olarak hesaplar ve belleğe yazar.
- **SEC ve SEC-DED Mod Desteği:**
  - **Standart SEC:** Tek bitlik hataları sendrom kelimesi üzerinden tespit eder ve otomatik düzeltir.
  - **SEC-DED (Genel Parite $P_0$):** Tüm kod kelimesi üzerine eklenen genel çift eşlik (even parity) biti sayesinde **tek bit hatalarını düzeltirken çift bit hatalarını yanlış düzeltme yapmadan tespit eder**.
- **Etkileşimli Yapay Hata Enjeksiyonu:** Bellek bloklarındaki herhangi bir veri ($D_m$) veya parite ($P_k, P_0$) hücresine tıklanarak tekli veya çoklu bit hatası (bit-flip) gerçek zamanlı simüle edilebilir.
- **Renk Kodlu Bellek Hücreleri ve Sendrom Analizi:**
  - Parite bitleri ($P_1, P_2, P_4, \dots$), genel parite biti ($P_0$), veri bitleri ($D_1, D_2, \dots$), bozulan bitler ve sendrom tarafından tespit edilip onarılan bit farklı renklerle görselleştirilir.
  - Sendrom kelimesi hem ikili ($S_2$) hem onluk ($S_{10}$) tabanda canlı olarak raporlanır.
- **Hızlı Test Araçları:** 8-bit ve 16-bit hazır veri şablonları, rastgele veri üreteci ve tek tıkla hata sıfırlama kontrolleri içerir.

---

## Teorik Arka Plan ve Matematiksel Model

### 1. Parite Biti Sayısının Hesaplanması

$m$ bitlik bir veri kelimesini tek bit hatalarına karşı koruyabilmek için gereken Hamming parite biti sayısı $k$, aşağıdaki eşitsizliği sağlayan en küçük tam sayıdır:

$$2^k \ge m + k + 1$$

| Veri Biti ($m$) | Hamming Parite Biti ($k$) | SEC Toplam Bit ($m + k$) | SEC-DED Toplam Bit ($m + k + 1$) | Ek Bellek Yükü (SEC-DED) |
|---:|---:|---:|---:|---:|
| 4 | 3 | 7 | 8 | %100.0 |
| 8 | 4 | 12 | 13 | %62.5 |
| 16 | 5 | 21 | 22 | %37.5 |
| 32 | 6 | 38 | 39 | %21.9 |

### 2. Bit Yerleşimi (8-Bit Örneği)

Parite bitleri `1`-tabanlı indekslemede $2^i$ ($1, 2, 4, 8, \dots$) konumlarına, veri bitleri diğer konumlara, SEC-DED genel parite biti ($P_0$) ise son konuma yerleştirilir:

| Pozisyon | `#1` | `#2` | `#3` | `#4` | `#5` | `#6` | `#7` | `#8` | `#9` | `#10` | `#11` | `#12` | `#13` |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **Rol** | $P_1$ | $P_2$ | $D_1$ | $P_4$ | $D_2$ | $D_3$ | $D_4$ | $P_8$ | $D_5$ | $D_6$ | $D_7$ | $D_8$ | $P_0$ |

Her $P_{2^i}$ parite biti, pozisyon numarasının ikili gösteriminde $2^i$ basamağı `1` olan tüm bitlerin `XOR` toplamını çift eşlik (even parity) kuralına göre denetler. Genel parite biti ise tüm bitlerin `XOR` toplamıdır:

$$P_0 = \bigoplus_{j=1}^{m+k} b_j$$

### 3. SEC-DED Sendrom Karar Tablosu

Bellekten okuma sırasında hesaplanan sendrom değeri $S$ ve genel eşlik kontrolü $P_{\text{genel}}$ birlikte değerlendirilerek hata türü belirlenir:

| Sendrom ($S$) | Genel Eşlik ($P_{\text{genel}}$) | Tespit Edilen Durum | Simülatör Aksiyonu |
|---|---|---|
| $S = 0$ | $0$ | **Hata Yok** | Veri doğrudan okunur, tüm hücreler yeşil doğrulanmış duruma geçer. |
| $S \neq 0$ | $1$ | **Tek Bit Hatası** (`#S` konumunda) | `#S` pozisyonundaki bit ters çevrilerek otomatik onarılır ve altın rengiyle işaretlenir. |
| $S = 0$ | $1$ | **$P_0$ Genel Parite Hatası** | Veri bitleri sağlamdır; yalnızca son konumdaki $P_0$ biti onarılır. |
| $S \neq 0$ | $0$ | **Çift Bit Hatası (SEC-DED)** | İki farklı bit bozulmuştur; hatalı düzeltmeyi önlemek için çift hata uyarısı verilir. |

---

## Proje Yapısı

```text
HammingSimulator/
├── HammingSimulator.csproj   # .NET 10 Windows Forms proje yapılandırması
├── Program.cs                # Uygulama giriş noktası
├── HammingSimulator.cs       # SEC / SEC-DED kodlama, hata enjeksiyonu ve sendrom motoru
├── MainForm.cs               # Etkileşimli bellek blokları ve Windows Forms arayüzü
├── .gitignore                # Derleme çıktıları (bin/, obj/) filtreleri
└── README.md                 # Proje dokümantasyonu
```

---

## Kurulum ve Çalıştırma

### Gereksinimler
- Windows işletim sistemi
- [.NET SDK](https://dotnet.microsoft.com/download) (`.NET 10.0` veya uyumlu Windows Desktop SDK)

### Derleme ve Başlatma

```powershell
# Projeyi derleyin
dotnet build

# Uygulamayı başlatın
dotnet run
```

### Kullanım Adımları
1. **Giriş Verisi** alanına ikili bir değer yazın (ör. `10110010`) veya **8-Bit Örnek** / **16-Bit Örnek** / **Rastgele** butonlarından birine tıklayın.
2. **Belleğe Yaz (Encode)** butonuna basarak parite bitlerinin hesaplanmış yerleşimini inceleyin.
3. **Bellek Blokları** üzerindeki herhangi bir kutucuğa tıklayarak tek bitlik (veya SEC-DED modunu test etmek için iki farklı kutucuğa tıklayarak çift bitlik) yapay hata oluşturun.
4. **Bellekten Oku, Sendrom Hesapla ve Düzelt** butonuna tıklayarak hesaplanan sendrom kelimesini ve otomatik düzeltme/tespit sonucunu gözlemleyin.

---

## Geliştirici

**Yunus Emre Aydınlı**
- GitHub: [@yemreaydinli](https://github.com/yemreaydinli)
