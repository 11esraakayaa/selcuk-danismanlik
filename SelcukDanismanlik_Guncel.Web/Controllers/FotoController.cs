using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SelcukDanismanlik_Guncel.Web.Services;

namespace SelcukDanismanlik_Guncel.Web.Controllers
{
    // =====================================================================
    //  YÜKLENEN ÖĞRENCİ FOTOĞRAFLARI (KVKK: kişisel veri)
    //  Fotoğraf wwwroot'ta DEĞİL; yalnızca bu adresten, yetki kontrolüyle verilir:
    //  öğrenci kendisi · şu anki danışmanı · kendi bölümünün başkanı (Yetki sınıfı).
    // =====================================================================
    [Authorize]
    public class FotoController : Controller
    {
        private readonly FotoServisi _foto;
        private readonly BilgiIslemApiIstemcisi _api;

        public FotoController(FotoServisi foto, BilgiIslemApiIstemcisi api)
        {
            _foto = foto;
            _api = api;
        }

        [HttpGet("/Foto/Ogrenci/{ogrenciNo}")]
        public async Task<IActionResult> Ogrenci(string ogrenciNo)
        {
            if (!VeriStandartlari.OgrenciNoGecerli(ogrenciNo)) return NotFound();

            var rol = User.Rol();
            var kimlik = User.Kimlik();
            if (!(rol == Roller.Ogrenci && kimlik == ogrenciNo))
            {
                var ogrenci = await _api.OgrenciGetir(ogrenciNo);
                if (ogrenci == null || !Yetki.OgrenciyiGorebilir(rol, kimlik, User.BirimKod(), ogrenci)) return NotFound();
            }

            var dosya = _foto.YuklenmisFoto(ogrenciNo);
            if (dosya == null) return NotFound();

            Response.Headers.CacheControl = "private, max-age=300";      // paylaşılan önbelleğe girmez
            return PhysicalFile(dosya.Value.Yol, dosya.Value.Tur);
        }
    }
}
