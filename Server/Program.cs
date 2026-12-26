using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;

namespace MyHttpServer;

internal class Server
{
    private const int Port = 8082;
    private const string Host = "localhost";

    private static readonly string WebRoot =
        Path.Combine(AppContext.BaseDirectory, "www");

    static async Task Main(string[] args)
    {
        using var server = new HttpListener();
        server.Prefixes.Add($"http://{Host}:{Port}/");

        Console.WriteLine($"Serving files from: {WebRoot}");

        if (!Directory.Exists(WebRoot))
        {
            Console.WriteLine("The www folder is missing from the output directory.");
            return;
        }

        server.Start();
        Console.WriteLine($"Server started at http://{Host}:{Port}/");

        while (true)
        {
            HttpListenerContext context = await server.GetContextAsync();

            try
            {
                await HandleRequest(context);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Request error: {ex.Message}");
                context.Response.Abort();
            }
        }
    }

    private static async Task HandleRequest(HttpListenerContext context)
    {
        HttpListenerRequest request = context.Request;
        using HttpListenerResponse response = context.Response;

        if (request.HttpMethod != "GET")
        {
            response.StatusCode = 405;
            response.Headers["Allow"] = "GET";
            return;
        }

        string path = Uri.UnescapeDataString(request.Url!.AbsolutePath)
            .TrimStart('/');

        if (path.Length == 0)
        {
            path = "index.html";
        }

        if (path.Contains('\\') || path.Contains(':') || path.Contains('\0'))
        {
            response.StatusCode = 400;
            return;
        }

        string fullPath = Path.GetFullPath(Path.Combine(WebRoot, path));

        if (!fullPath.StartsWith(
                WebRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            response.StatusCode = 403;
            return;
        }

        string? contentType = GetContentType(Path.GetExtension(fullPath));

        if (contentType is null || !File.Exists(fullPath))
        {
            Console.WriteLine($"404 - {fullPath}");
            response.StatusCode = 404;
            return;
        }

        byte[] content = await File.ReadAllBytesAsync(fullPath);

        response.ContentType = contentType;
        response.ContentLength64 = content.Length;

        await response.OutputStream.WriteAsync(content);

        Console.WriteLine($"200 - {fullPath} ({contentType})");
    }

    private static string? GetContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            _ => null
        };
    }
}