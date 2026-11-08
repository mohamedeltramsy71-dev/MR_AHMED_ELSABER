using LmsPlatform.API.Extensions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class SpaHostingTests
{
    [Theory]
    [InlineData("GET", "/")]
    [InlineData("GET", "/login")]
    [InlineData("GET", "/student/courses/12")]
    [InlineData("GET", "/teacher/dashboard")]
    [InlineData("HEAD", "/login")]
    [InlineData("GET", "/apixyz")]          // يبدأ بنفس الحروف لكنه ليس مقطع /api
    public void ClientRoutes_GetIndexHtml(string method, string path)
        => Assert.True(SpaFallback.IsClientRoute(method, new PathString(path)));

    [Theory]
    [InlineData("POST", "/login")]
    [InlineData("DELETE", "/student/courses/1")]
    [InlineData("GET", "/api/students")]
    [InlineData("GET", "/API/students")]    // غير حساس لحالة الأحرف
    [InlineData("GET", "/api/does-not-exist")]
    [InlineData("GET", "/hubs/app")]
    [InlineData("GET", "/uploads/courses/a.jpg")]
    [InlineData("GET", "/swagger/index.html")]
    [InlineData("GET", "/health")]
    [InlineData("GET", "/dev/hub-test.html")]
    [InlineData("GET", "/main-ABCDEFGH.js")]  // ملف مفقود = 404 حقيقي
    [InlineData("GET", "/favicon.ico")]
    public void ApiFilesAndNonGet_Stay404(string method, string path)
        => Assert.False(SpaFallback.IsClientRoute(method, new PathString(path)));

    [Theory]
    [InlineData("/uploads/courses/4794ce094e074bf9a06d476166e5cf64.jpeg", "public, max-age=2592000, immutable")]
    [InlineData("/main-UWNQ6X3H.js", "public, max-age=31536000, immutable")]
    [InlineData("/styles-5INURTSO.css", "public, max-age=31536000, immutable")]
    [InlineData("/chunk-ABCD1234.js", "public, max-age=31536000, immutable")]
    [InlineData("/polyfills-FFHMD2TL.js", "public, max-age=31536000, immutable")]
    [InlineData("/main.0a1b2c3d4e5f6a7b.js", "public, max-age=31536000, immutable")]
    [InlineData("/media/roboto-ABCDEF12.woff2", "public, max-age=31536000, immutable")]
    public void HashedAssetsAndUploads_AreCachedLong(string path, string expected)
        => Assert.Equal(expected, StaticCachePolicy.CacheControlFor(new PathString(path)));

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/favicon.ico")]
    [InlineData("/assets/logo-transparent.png")]   // اسم طويل لكنه ليس Hash
    [InlineData("/Cairo-Regular.ttf")]
    [InlineData("/main.js")]
    [InlineData("/ngsw.json")]
    public void IndexAndUnhashedFiles_AreAlwaysRevalidated(string path)
        => Assert.Equal("no-cache", StaticCachePolicy.CacheControlFor(new PathString(path)));
}