using System.Net;

namespace SelcukDanismanlik_Guncel.Web.Services
{
    // Okul servisine (Selçuk Üniversitesi Test API) ulaşılamazsa uygulama çökmesin; kullanıcıya anlaşılır bir sayfa gösterilsin
    public class ApiHataMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ApiHataMiddleware> _log;

        public ApiHataMiddleware(RequestDelegate next, ILogger<ApiHataMiddleware> log)
        {
            _next = next;
            _log = log;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (ApiBaglantiHatasi ex)
            {
                _log.LogWarning(ex, "Bilgi İşlem API hatası");
                if (context.Response.HasStarted) throw;

                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.WriteAsync($@"<!DOCTYPE html>
<html lang=""tr""><head><meta charset=""utf-8""><title>Okul servisine ulaşılamıyor</title>
<style>
body{{margin:0;font-family:'Segoe UI',system-ui,sans-serif;background:#F7F5EF;color:#0F1F3D;display:flex;align-items:center;justify-content:center;min-height:100vh}}
.k{{background:#fff;border:1px solid #E6E1D3;border-top:6px solid #F2B705;border-radius:16px;padding:36px 40px;max-width:560px;box-shadow:0 10px 30px rgba(15,31,61,.08)}}
h1{{margin:0 0 10px;font-size:22px}} p{{color:#5B6478;line-height:1.6}} code{{background:#F6F3EA;padding:2px 6px;border-radius:6px}}
a{{display:inline-block;margin-top:10px;background:#F2B705;color:#0F1F3D;padding:10px 18px;border-radius:10px;font-weight:700;text-decoration:none}}
</style></head><body><div class=""k"">
<h1>⚠ Okul servisine ulaşılamıyor</h1>
<p>{WebUtility.HtmlEncode(ex.Message)}</p>
<p>Öğrenci ve personel bilgileri okul servisinden (<b>Selçuk Üniversitesi Test API</b> · <code>tf.selcuk.edu.tr/testapi</code>) alınmaktadır.
Lütfen internet bağlantınızı ve <code>appsettings.json → OkulServisi:BaseUrl</code> ayarını kontrol edin.</p>
<a href=""javascript:location.reload()"">Tekrar Dene</a>
</div></body></html>");
            }
        }
    }
}
