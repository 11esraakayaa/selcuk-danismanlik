using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // =====================================================================
    //  EXCEL (.xlsx) OLUŞTURUCU
    //  Harici paket kullanmadan, Office Open XML formatında Excel dosyası üretir.
    //  Bir .xlsx dosyası aslında içinde XML dosyaları olan bir ZIP arşividir.
    //  Kullanım:
    //      var excel = new ExcelOlusturucu();
    //      excel.SayfaEkle("Öğrenciler", basliklar, satirlar);
    //      byte[] dosya = excel.Olustur();
    // =====================================================================
    public class ExcelOlusturucu
    {
        public const string IcerikTuru = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly List<(string Ad, string[] Basliklar, List<object?[]> Satirlar)> _sayfalar = new();

        public ExcelOlusturucu SayfaEkle(string ad, string[] basliklar, IEnumerable<object?[]> satirlar)
        {
            _sayfalar.Add((SayfaAdiTemizle(ad), basliklar, satirlar.ToList()));
            return this;
        }

        public byte[] Olustur()
        {
            if (_sayfalar.Count == 0) SayfaEkle("Sayfa1", new[] { "Kayıt yok" }, new List<object?[]>());

            using var bellek = new MemoryStream();
            using (var zip = new ZipArchive(bellek, ZipArchiveMode.Create, leaveOpen: true))
            {
                Yaz(zip, "[Content_Types].xml", IcerikTurleri());
                Yaz(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");
                Yaz(zip, "xl/workbook.xml", CalismaKitabi());
                Yaz(zip, "xl/_rels/workbook.xml.rels", CalismaKitabiIliskileri());
                Yaz(zip, "xl/styles.xml", Stiller());

                for (int i = 0; i < _sayfalar.Count; i++)
                    Yaz(zip, $"xl/worksheets/sheet{i + 1}.xml", Sayfa(_sayfalar[i].Basliklar, _sayfalar[i].Satirlar));
            }
            return bellek.ToArray();
        }

        // ------------------------------------------------------------------
        private static void Yaz(ZipArchive zip, string yol, string icerik)
        {
            var giris = zip.CreateEntry(yol, CompressionLevel.Optimal);
            using var akis = new StreamWriter(giris.Open(), new UTF8Encoding(false));
            akis.Write(icerik);
        }

        private string IcerikTurleri()
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
            sb.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
            sb.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
            sb.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
            sb.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
            for (int i = 0; i < _sayfalar.Count; i++)
                sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
            sb.Append("</Types>");
            return sb.ToString();
        }

        private string CalismaKitabi()
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
            for (int i = 0; i < _sayfalar.Count; i++)
                sb.Append($"<sheet name=\"{Kacis(_sayfalar[i].Ad)}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
            sb.Append("</sheets></workbook>");
            return sb.ToString();
        }

        private string CalismaKitabiIliskileri()
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
            for (int i = 0; i < _sayfalar.Count; i++)
                sb.Append($"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>");
            sb.Append($"<Relationship Id=\"rId{_sayfalar.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
            sb.Append("</Relationships>");
            return sb.ToString();
        }

        // Stil 0: varsayılan · 1: başlık (kalın, lacivert zemin) · 2: metin (kenarlıklı) · 3: sayı · 4: ondalık sayı
        private static string Stiller() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"#,##0.00\"/></numFmts>" +
            "<fonts count=\"2\">" +
            "<font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font>" +
            "</fonts>" +
            "<fills count=\"3\">" +
            "<fill><patternFill patternType=\"none\"/></fill>" +
            "<fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF0F1F3D\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
            "</fills>" +
            "<borders count=\"2\">" +
            "<border><left/><right/><top/><bottom/><diagonal/></border>" +
            "<border><left style=\"thin\"><color rgb=\"FFD9D4C5\"/></left><right style=\"thin\"><color rgb=\"FFD9D4C5\"/></right>" +
            "<top style=\"thin\"><color rgb=\"FFD9D4C5\"/></top><bottom style=\"thin\"><color rgb=\"FFD9D4C5\"/></bottom><diagonal/></border>" +
            "</borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"5\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\" wrapText=\"1\"/></xf>" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"top\" wrapText=\"1\"/></xf>" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"top\"/></xf>" +
            "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"top\"/></xf>" +
            "</cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>";

        private static string Sayfa(string[] basliklar, List<object?[]> satirlar)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");

            // Başlık satırı sabit (aşağı kaydırınca görünür kalır)
            sb.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");

            // Sütun genişlikleri: içeriğe göre yaklaşık
            sb.Append("<cols>");
            for (int c = 0; c < basliklar.Length; c++)
            {
                var enUzun = basliklar[c].Length;
                foreach (var s in satirlar)
                    if (c < s.Length && s[c] != null)
                        enUzun = Math.Max(enUzun, Math.Min(60, Metin(s[c]).Length));
                var genislik = Math.Clamp(enUzun + 3, 8, 62);
                sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{genislik}\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");

            sb.Append("<sheetData>");
            sb.Append("<row r=\"1\">");
            for (int c = 0; c < basliklar.Length; c++)
                sb.Append($"<c r=\"{Hucre(c, 1)}\" t=\"inlineStr\" s=\"1\"><is><t>{Kacis(basliklar[c])}</t></is></c>");
            sb.Append("</row>");

            for (int r = 0; r < satirlar.Count; r++)
            {
                var satirNo = r + 2;
                sb.Append($"<row r=\"{satirNo}\">");
                var satir = satirlar[r];
                for (int c = 0; c < basliklar.Length; c++)
                {
                    var deger = c < satir.Length ? satir[c] : null;
                    var adres = Hucre(c, satirNo);
                    switch (deger)
                    {
                        case null:
                            sb.Append($"<c r=\"{adres}\" s=\"2\"/>");
                            break;
                        case int or long or short or byte:
                            sb.Append($"<c r=\"{adres}\" s=\"3\"><v>{Convert.ToString(deger, CultureInfo.InvariantCulture)}</v></c>");
                            break;
                        case decimal or double or float:
                            sb.Append($"<c r=\"{adres}\" s=\"4\"><v>{Convert.ToString(deger, CultureInfo.InvariantCulture)}</v></c>");
                            break;
                        default:
                            sb.Append($"<c r=\"{adres}\" t=\"inlineStr\" s=\"2\"><is><t xml:space=\"preserve\">{Kacis(Metin(deger))}</t></is></c>");
                            break;
                    }
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData>");

            if (basliklar.Length > 0)
                sb.Append($"<autoFilter ref=\"A1:{Hucre(basliklar.Length - 1, Math.Max(1, satirlar.Count + 1))}\"/>");

            sb.Append("</worksheet>");
            return sb.ToString();
        }

        private static string Metin(object? deger) => deger switch
        {
            null => string.Empty,
            bool b => b ? "Evet" : "Hayır",
            DateTime d => d.ToString("dd.MM.yyyy HH:mm", new CultureInfo("tr-TR")),
            _ => Convert.ToString(deger, new CultureInfo("tr-TR")) ?? string.Empty
        };

        // 0 → A, 25 → Z, 26 → AA ...
        private static string Hucre(int sutun, int satir)
        {
            var ad = string.Empty;
            var n = sutun + 1;
            while (n > 0)
            {
                var m = (n - 1) % 26;
                ad = (char)('A' + m) + ad;
                n = (n - 1) / 26;
            }
            return ad + satir;
        }

        // XML'de geçersiz karakterleri temizler ve özel karakterleri kaçışlar
        private static string Kacis(string metin)
        {
            var temiz = new string(metin.Where(ch => ch == '\t' || ch == '\n' || ch == '\r' || ch >= 0x20).ToArray());
            return SecurityElement.Escape(temiz) ?? string.Empty;
        }

        private static string SayfaAdiTemizle(string ad)
        {
            foreach (var ch in new[] { '\\', '/', '?', '*', '[', ']', ':' }) ad = ad.Replace(ch, '-');
            return ad.Length > 31 ? ad[..31] : ad;
        }
    }
}
