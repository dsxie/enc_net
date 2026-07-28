using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace ConsoleApp1.Api
{
    /// <summary>
    /// Kettle SM4 解密 HTTP 服务入口。
    ///
    /// 启动示例：KettleSM4DecryptorApi.exe --port 8088
    /// 接口契约：POST /decrypt  JSON 数组入/出；GET /health 探活；GET / 帮助页。
    /// </summary>
    internal class Program
    {
        /// <summary>默认端口，可被命令行 --port 覆盖</summary>
        private const int DEFAULT_PORT = 9099;

        /// <summary>最大请求体大小（与老版本默认同步，留余量给大字段）</summary>
        private const int MAX_REQUEST_BODY = 16 * 1024 * 1024;

        /// <summary>--verbose 时日志里打印的 body 字节上限（避免大 JSON 刷屏）</summary>
        private const int LOG_BODY_MAX_BYTES = 2048;

        /// <summary>是否在 stderr 打印请求/响应 body 完整内容；默认仅打印摘要行</summary>
        private static bool _verbose;

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        /// <summary>简易 HTML 帮助页缓存</summary>
        private static string _helpPageCache;

        static int Main(string[] args)
        {
            int port;
            if (!TryParsePort(args, out port))
            {
                port = DEFAULT_PORT;
            }
            _verbose = ParseVerboseFlag(args);

            string prefix = string.Format("http://+:{0}/", port);
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add(prefix);

            try
            {
                listener.Start();
            }
            catch (HttpListenerException ex)
            {
                Console.Error.WriteLine(string.Format("[ERROR] 监听 {0} 失败：{1}", prefix, ex.Message));
                Console.Error.WriteLine(string.Format(
                    "[ERROR] 若是 URL 命名空间权限问题，请以管理员身份运行：netsh http add urlacl url={0} user=Everyone",
                    prefix));
                return 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(string.Format("[ERROR] 启动失败：{0}", ex.Message));
                return 1;
            }

            Console.Error.WriteLine(string.Format("[INFO] KettleSM4DecryptorApi 已启动，监听 {0}", prefix));
            Console.Error.WriteLine(string.Format("[INFO] 调用示例：curl -X POST http://localhost:{0}/decrypt -H \"Content-Type: application/json\" -d @测试数据.json", port));
            Console.Error.WriteLine(string.Format("[INFO] 探活：curl http://localhost:{0}/health", port));
            Console.Error.WriteLine(string.Format("[INFO] 帮助：浏览器访问 http://localhost:{0}/", port));
            Console.Error.WriteLine("[INFO] 按 Ctrl+C 退出");

            while (true)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = listener.GetContext();
                }
                catch (HttpListenerException)
                {
                    // 监听器关闭
                    break;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(string.Format("[WARN] 接收请求异常：{0}", ex.Message));
                    continue;
                }

                ThreadPool.QueueUserWorkItem(HandleRequest, ctx);
            }

            try
            {
                listener.Stop();
                listener.Close();
            }
            catch
            {
                // 忽略关闭异常
            }

            return 0;
        }

        /// <summary>
        /// 解析 --port &lt;int&gt; 参数；未指定返回默认端口。
        /// </summary>
        private static bool TryParsePort(string[] args, out int port)
        {
            port = DEFAULT_PORT;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--port", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(args[i + 1], out port) && port > 0 && port < 65536)
                    {
                        return true;
                    }
                    Console.Error.WriteLine(string.Format("[WARN] 忽略非法端口参数：{0}", args[i + 1]));
                    port = DEFAULT_PORT;
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 单个请求处理入口。
        /// </summary>
        private static void HandleRequest(object state)
        {
            HttpListenerContext ctx = (HttpListenerContext)state;
            string path = (ctx.Request.Url != null ? ctx.Request.Url.AbsolutePath : "/").TrimEnd('/');
            if (string.IsNullOrEmpty(path))
            {
                path = "/";
            }
            string method = ctx.Request.HttpMethod;
            string remote = ctx.Request.RemoteEndPoint != null ? ctx.Request.RemoteEndPoint.ToString() : "unknown";

            try
            {
                if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase) && string.Equals(path, "/decrypt", StringComparison.OrdinalIgnoreCase))
                {
                    HandleDecrypt(ctx, remote);
                }
                else if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) && string.Equals(path, "/health", StringComparison.OrdinalIgnoreCase))
                {
                    HandleHealth(ctx);
                }
                else if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) && (path == "/" || string.IsNullOrEmpty(path)))
                {
                    HandleHelpPage(ctx);
                }
                else
                {
                    WriteJson(ctx, 404, "{\"error\":\"Not Found\"}");
                    Console.Error.WriteLine(string.Format("[INFO] {0} {1} from {2} -> 404", method, path, remote));
                }
            }
            catch (Exception ex)
            {
                try
                {
                    WriteJson(ctx, 500, "{\"error\":\"" + EscapeJson(ex.Message) + "\"}");
                }
                catch
                {
                    // 客户端可能已断开
                }
                Console.Error.WriteLine(string.Format("[ERROR] {0} {1} from {2} -> {3}", method, path, remote, ex.Message));
            }
            finally
            {
                try
                {
                    ctx.Response.Close();
                }
                catch
                {
                    // 忽略
                }
            }
        }

        /// <summary>
        /// POST /decrypt 主业务。
        /// </summary>
        private static void HandleDecrypt(HttpListenerContext ctx, string remote)
        {
            // 限制请求体大小
            if (ctx.Request.ContentLength64 > MAX_REQUEST_BODY)
            {
                WriteJson(ctx, 413, "{\"error\":\"请求体超过 16MB 上限\"}");
                Console.Error.WriteLine(string.Format("[WARN] {0} POST /decrypt 请求体过大 ({1} bytes)", remote, ctx.Request.ContentLength64));
                return;
            }

            string body;
            using (var reader = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding ?? Encoding.UTF8))
            {
                body = reader.ReadToEnd();
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                WriteJson(ctx, 400, "{\"error\":\"请求体为空\"}");
                Console.Error.WriteLine(string.Format("[WARN] {0} POST /decrypt 请求体为空", remote));
                return;
            }

            // [REQ] 摘要：每次请求的关键信息（远程、字节数、时间戳）
            string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Console.Error.WriteLine(string.Format(
                "[REQ] {0} {1} POST /decrypt body_bytes={2}",
                ts, remote, body.Length));
            if (_verbose)
            {
                Console.Error.WriteLine("  [IN]  " + TruncateForLog(body));
            }

            DecryptResult result;
            try
            {
                result = Sm4Decryptor.DecryptJson(body);
            }
            catch (Exception ex)
            {
                WriteJson(ctx, 400, "{\"error\":\"JSON 解析失败：" + EscapeJson(ex.Message) + "\"}");
                Console.Error.WriteLine(string.Format("[WARN] {0} POST /decrypt 解析失败：{1}", remote, ex.Message));
                return;
            }

            WriteRaw(ctx, 200, result.OutputJson, "application/json");

            // [RESP] 摘要：每次响应的关键信息（记录数、加密字段统计、耗时）
            Console.Error.WriteLine(string.Format(
                "[RESP] {0} status=200 records={1} decrypted={2} failed={3} elapsed={4:F3}s body_bytes={5}",
                ts, result.TotalRecords, result.TotalDecrypted, result.TotalFailed, result.ElapsedSeconds, result.OutputJson.Length));
            if (_verbose)
            {
                Console.Error.WriteLine("  [OUT] " + TruncateForLog(result.OutputJson));
            }
        }

        /// <summary>
        /// GET /health 健康检查。
        /// </summary>
        private static void HandleHealth(HttpListenerContext ctx)
        {
            WriteJson(ctx, 200, "{\"status\":\"ok\"}");
        }

        /// <summary>
        /// GET / 帮助页（HTML，避免实施人员忘记接口）。
        /// </summary>
        private static void HandleHelpPage(HttpListenerContext ctx)
        {
            if (_helpPageCache == null)
            {
                _helpPageCache = BuildHelpPage();
            }
            WriteRaw(ctx, 200, _helpPageCache, "text/html; charset=utf-8");
        }

        private static string BuildHelpPage()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><title>Kettle SM4 解密 API</title>");
            sb.AppendLine("<style>body{font-family:Arial,Helvetica,sans-serif;max-width:780px;margin:30px auto;padding:0 16px;color:#222;}h1{color:#1a4d8c;}code,pre{background:#f4f6fa;padding:2px 6px;border-radius:4px;font-family:Consolas,Menlo,monospace;}pre{padding:12px;overflow-x:auto;border:1px solid #e2e6ef;}table{border-collapse:collapse;margin-top:12px;}td,th{border:1px solid #d6dbe5;padding:6px 10px;text-align:left;}</style>");
            sb.AppendLine("</head><body>");
            sb.AppendLine("<h1>Kettle SM4 解密 API</h1>");
            sb.AppendLine("<p>本服务把 <code>encryv1_</code> 开头的密文字段自动解密，其它字段原样保留。</p>");
            sb.AppendLine("<h2>POST /decrypt</h2>");
            sb.AppendLine("<p>请求体为 JSON 数组，响应为解密后的 JSON 数组（格式与 stdin 版本完全一致）。</p>");
            sb.AppendLine("<pre>curl -X POST http://localhost:" + DEFAULT_PORT + "/decrypt ^\n  -H \"Content-Type: application/json\" ^\n  -d @测试数据.json</pre>");
            sb.AppendLine("<h2>辅助接口</h2>");
            sb.AppendLine("<table><thead><tr><th>方法</th><th>路径</th><th>用途</th></tr></thead>");
            sb.AppendLine("<tbody><tr><td>GET</td><td>/health</td><td>健康检查，返回 {\"status\":\"ok\"}</td></tr>");
            sb.AppendLine("<tr><td>GET</td><td>/</td><td>本帮助页</td></tr></tbody></table>");
            sb.AppendLine("<h2>部署提示</h2>");
            sb.AppendLine("<ul><li>若监听失败提示 URL 命名空间权限，请以管理员身份执行：<br><code>netsh http add urlacl url=http://+:" + DEFAULT_PORT + "/ user=Everyone</code></li>");
            sb.AppendLine("<li>开放 Windows 防火墙入站：<br><code>netsh advfirewall firewall add rule name=\"KettleSM4DecryptorApi\" dir=in action=allow protocol=TCP localport=" + DEFAULT_PORT + "</code></li>");
            sb.AppendLine("<li>更换端口启动：<br><code>KettleSM4DecryptorApi.exe --port 9090</code></li>");
            sb.AppendLine("<li>调试时把每次请求/响应 body 完整内容打到 stderr：<br><code>KettleSM4DecryptorApi.exe --verbose</code>（默认仅打摘要行 [REQ] / [RESP]）</li></ul>");
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        /// <summary>
        /// 输出 JSON 响应。
        /// </summary>
        private static void WriteJson(HttpListenerContext ctx, int status, string json)
        {
            WriteRaw(ctx, status, json, "application/json; charset=utf-8");
        }

        /// <summary>
        /// 输出原始响应（含 Content-Type）。
        /// </summary>
        private static void WriteRaw(HttpListenerContext ctx, int status, string body, string contentType)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(body);

            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = contentType;
            ctx.Response.ContentLength64 = buffer.Length;
            ctx.Response.ContentEncoding = Encoding.UTF8;
            ctx.Response.OutputStream.Write(buffer, 0, buffer.Length);
        }

        /// <summary>
        /// 转义 JSON 字符串中可能破坏结构的字符。
        /// </summary>
        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }

        /// <summary>
        /// 解析 --verbose / --log-body 选项；任一出现即开启 body 完整打印。
        /// </summary>
        private static bool ParseVerboseFlag(string[] args)
        {
            if (args == null)
            {
                return false;
            }
            foreach (var a in args)
            {
                if (string.Equals(a, "--verbose", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "--log-body", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 按 UTF-8 字节数截断 body 用于日志输出；超出则追加 (truncated, total=N bytes)。
        /// </summary>
        private static string TruncateForLog(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            int total = Encoding.UTF8.GetByteCount(s);
            if (total <= LOG_BODY_MAX_BYTES)
            {
                return s;
            }
            // 简化策略：按字符数粗略截断（中文 UTF-8 占 3 byte，按 max/2 估上限）
            int maxChars = Math.Min(s.Length, LOG_BODY_MAX_BYTES / 2);
            return s.Substring(0, maxChars) + "... (truncated, total=" + total + " bytes)";
        }
    }
}
