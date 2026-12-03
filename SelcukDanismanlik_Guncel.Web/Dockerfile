# ---- Danışmanlık sitesi (okul bilgileri Selçuk Üniversitesi Test API'sinden) ----
# Derleme bağlamı: çözüm klasörü (docker compose bunu ayarlar)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS derleme
WORKDIR /src
COPY Ortak/ Ortak/
COPY SQL/ SQL/
COPY SelcukDanismanlik_Guncel.Web/SelcukDanismanlik_Guncel.Web.csproj SelcukDanismanlik_Guncel.Web/
RUN dotnet restore SelcukDanismanlik_Guncel.Web/SelcukDanismanlik_Guncel.Web.csproj
COPY SelcukDanismanlik_Guncel.Web/ SelcukDanismanlik_Guncel.Web/
RUN dotnet publish SelcukDanismanlik_Guncel.Web/SelcukDanismanlik_Guncel.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    TZ=Europe/Istanbul
COPY --from=derleme /app .
# Oturum anahtarları ve fotoğraflar kalıcı birimlerde tutulur
RUN mkdir -p /veri/anahtarlar /veri/fotograflar && chown -R $APP_UID /veri
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SelcukDanismanlik_Guncel.Web.dll"]
