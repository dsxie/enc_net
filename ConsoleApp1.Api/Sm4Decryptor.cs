using MyModularity.Encryption4;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;

namespace ConsoleApp1.Api
{
    /// <summary>
    /// SM4 解密核心逻辑。stdin 版本与 HTTP 版本共用同一套规则。
    /// </summary>
    public static class Sm4Decryptor
    {
        /// <summary>固定 SM4 解密密钥</summary>
        public const string SM4_KEY = "wanda_A0000000000001000000000000000002";

        /// <summary>密文自动识别前缀</summary>
        public const string CIPHER_PREFIX = "encryv1_";

        /// <summary>
        /// 解密 JSON 数组中所有以 encryv1_ 开头的字符串字段，失败保留原值。
        /// </summary>
        /// <param name="inputJson">输入 JSON 数组字符串；空或空白返回空数组</param>
        /// <returns>解密结果，含输出 JSON、记录数、字段统计、耗时</returns>
        public static DecryptResult DecryptJson(string inputJson)
        {
            Stopwatch sw = Stopwatch.StartNew();

            var serializer = new JavaScriptSerializer();

            if (string.IsNullOrWhiteSpace(inputJson))
            {
                sw.Stop();
                return new DecryptResult("[]", 0, 0, 0, sw.Elapsed.TotalSeconds);
            }

            var rows = serializer.Deserialize<List<Dictionary<string, object>>>(inputJson);

            if (rows == null || rows.Count == 0)
            {
                sw.Stop();
                return new DecryptResult("[]", 0, 0, 0, sw.Elapsed.TotalSeconds);
            }

            // 同一实例处理所有行
            SM4Service sm4 = new SM4Service();
            int totalDecrypted = 0;
            int totalFailed = 0;

            foreach (var row in rows)
            {
                // 复制键列表，避免遍历时修改集合
                var keys = new List<string>(row.Keys);

                foreach (var key in keys)
                {
                    var value = row[key];
                    string strValue = value as string;

                    if (strValue != null && strValue.StartsWith(CIPHER_PREFIX))
                    {
                        string decrypted = null;
                        try
                        {
                            // DecryptByJava 内部吞了部分异常并返回错误占位串
                            decrypted = sm4.DecryptByJava(strValue, SM4_KEY);
                        }
                        catch
                        {
                            decrypted = null;
                        }

                        // 失败判定：抛异常、返回 null、或 "解密出错:" 占位串
                        if (!string.IsNullOrEmpty(decrypted) && !decrypted.StartsWith("解密出错:"))
                        {
                            row[key] = decrypted;
                            totalDecrypted++;
                        }
                        else
                        {
                            totalFailed++;
                        }
                    }
                }
            }

            string outputJson = serializer.Serialize(rows);
            sw.Stop();

            return new DecryptResult(outputJson, rows.Count, totalDecrypted, totalFailed, sw.Elapsed.TotalSeconds);
        }
    }

    /// <summary>
    /// 解密结果输出。
    /// </summary>
    public sealed class DecryptResult
    {
        public string OutputJson { get; private set; }
        public int TotalRecords { get; private set; }
        public int TotalDecrypted { get; private set; }
        public int TotalFailed { get; private set; }
        public double ElapsedSeconds { get; private set; }

        public DecryptResult(string outputJson, int totalRecords, int totalDecrypted, int totalFailed, double elapsedSeconds)
        {
            OutputJson = outputJson;
            TotalRecords = totalRecords;
            TotalDecrypted = totalDecrypted;
            TotalFailed = totalFailed;
            ElapsedSeconds = elapsedSeconds;
        }
    }
}
