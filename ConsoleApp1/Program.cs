using MyModularity.Encryption4;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Web.Script.Serialization;

namespace ConsoleApp1
{
    /// <summary>
    /// Kettle SM4 解密工具
    ///
    /// 从 stdin 读取 JSON 数组，自动识别以 encryv1_ 开头的加密字段并解密，
    /// 将解密后的完整 JSON 数组输出到 stdout。
    /// 支持批量处理，最大约 1000 条记录。
    ///
    /// 密钥固定: wanda_A0000000000001000000000000000002
    /// 密文前缀: encryv1_
    ///
    /// 用法: KettleSM4Decryptor.exe < input.json > output.json
    /// 或通过管道: type input.json | KettleSM4Decryptor.exe
    /// </summary>
    class Program
    {
        /// <summary>固定 SM4 解密密钥</summary>
        private const string SM4_KEY = "wanda_A0000000000001000000000000000002";

        /// <summary>密文固定前缀，传入的值会被自动检测并拼接</summary>
        private const string CIPHER_PREFIX = "encryv1_";

        static int Main(string[] args)
        {
            // 性能计时器
            Stopwatch sw = Stopwatch.StartNew();

            try
            {
                // 从 stdin 读取完整 JSON 输入
                string inputJson = Console.In.ReadToEnd();

                // 空输入直接返回空数组
                if (string.IsNullOrWhiteSpace(inputJson))
                {
                    Console.Error.WriteLine(string.Format("[INFO] 处理完成: 共 0 条记录, 耗时 {0:F3}s", sw.Elapsed.TotalSeconds));
                    Console.WriteLine("[]");
                    return 0;
                }

                // 解析 JSON 数组
                // 性能备忘（实测：1000x10 半解密=0.327s，1000x20 半解密=0.494s，1000x30 半解密=0.735s，线性 OK）
                // 如遇宽表 / 大字段，建议改用 Json.NET（Newtonsoft.Json）替代 JavaScriptSerializer：
                //   反射开销低 3-5 倍，且无 2MB MaxJsonLength 默认上限
                // 临时扩大当前限制（不切换库）的写法：
                // var serializer = new JavaScriptSerializer() { MaxJsonLength = int.MaxValue, RecursionLimit = int.MaxValue };
                var serializer = new JavaScriptSerializer();
                var rows = serializer.Deserialize<List<Dictionary<string, object>>>(inputJson);

                if (rows == null || rows.Count == 0)
                {
                    Console.Error.WriteLine(string.Format("[INFO] 处理完成: 共 0 条记录, 耗时 {0:F3}s", sw.Elapsed.TotalSeconds));
                    Console.WriteLine("[]");
                    return 0;
                }

                // 初始化解密器（复用同一实例处理所有行）
                SM4Service sm4 = new SM4Service();

                // 统计计数器
                int totalDecrypted = 0;
                int totalFailed = 0;

                // 逐行扫描，自动识别 encryv1_ 开头的字段并解密
                foreach (var row in rows)
                {
                    // 复制键列表，避免遍历时修改集合
                    var keys = new List<string>(row.Keys);

                    foreach (var key in keys)
                    {
                        var value = row[key];

                        // 只处理字符串类型且以 encryv1_ 开头的值
                        string strValue = value as string;
                        if (strValue != null && strValue.StartsWith(CIPHER_PREFIX))
                        {
                            string decrypted = null;
                            try
                            {
                                // DecryptByJava 内部吞了部分异常并返回错误占位串
                                // 这里既捕获异常，又检查返回值，失败时保持原值
                                decrypted = sm4.DecryptByJava(strValue, SM4_KEY);
                            }
                            catch (Exception)
                            {
                                decrypted = null;
                            }

                            // 失败判定：抛异常、返回 null、或返回 "解密出错:" 占位串
                            if (!string.IsNullOrEmpty(decrypted) && !decrypted.StartsWith("解密出错:"))
                            {
                                row[key] = decrypted;
                                totalDecrypted++;
                            }
                            else
                            {
                                // 失败：保留原密文
                                totalFailed++;
                            }
                        }
                    }
                }

                // 输出解密后的完整 JSON
                // 如启用 MaxJsonLength（见上方注释），此处序列化时同样需要传 MaxJsonLength：
                //   var serializer = new System.Web.Script.Serialization.JavaScriptSerializer() { MaxJsonLength = int.MaxValue };
                string outputJson = serializer.Serialize(rows);
                Console.WriteLine(outputJson);

                // 输出统计摘要到 stderr
                sw.Stop();
                Console.Error.WriteLine(string.Format(
                    "[INFO] 处理完成: 共 {0} 条记录, 解密 {1} 个字段, 失败 {2} 个, 耗时 {3:F3}s",
                    rows.Count, totalDecrypted, totalFailed, sw.Elapsed.TotalSeconds));
                return 0;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Console.Error.WriteLine(string.Format("[ERROR] {0}", ex.Message));
                Console.Error.WriteLine(string.Format("[INFO] 处理完成: 共 0 条记录, 解密 0 个字段, 耗时 {0:F3}s", sw.Elapsed.TotalSeconds));
                return 1;
            }
        }
    }
}
