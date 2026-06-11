using System;
using System.Text;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine.Networking;

namespace DailyPlan.Core
{
    /// <summary>
    /// HTTP/JSON API 封裝。base URL 可設定（ServerConfig），
    /// 計分、重置等全部由 server 決定，client 只收結果。
    /// </summary>
    public class ApiClient
    {
        private readonly string _baseUrl;
        private string _token;

        public ApiClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        public void SetToken(string token) => _token = token;

        public UniTask<T> GetAsync<T>(string path)
        {
            return SendAsync<T>(UnityWebRequest.Get(_baseUrl + path));
        }

        public UniTask<T> PostAsync<T>(string path, object body = null)
        {
            var req = new UnityWebRequest(_baseUrl + path, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(body == null ? "{}" : JsonConvert.SerializeObject(body))),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            req.SetRequestHeader("Content-Type", "application/json");
            return SendAsync<T>(req);
        }

        private async UniTask<T> SendAsync<T>(UnityWebRequest req)
        {
            using (req)
            {
                req.timeout = 10;
                if (!string.IsNullOrEmpty(_token))
                    req.SetRequestHeader("Authorization", "Bearer " + _token);

                try
                {
                    await req.SendWebRequest();
                }
                catch (UnityWebRequestException e)
                {
                    throw new ApiException((int)e.ResponseCode, ParseErrorMessage(e.Text) ?? e.Message);
                }
                return JsonConvert.DeserializeObject<T>(req.downloadHandler.text);
            }
        }

        private static string ParseErrorMessage(string body)
        {
            if (string.IsNullOrEmpty(body))
                return null;
            try
            {
                var err = JsonConvert.DeserializeObject<ErrorBody>(body);
                return string.IsNullOrEmpty(err?.error) ? null : err.error;
            }
            catch
            {
                return null;
            }
        }

        [Serializable]
        private class ErrorBody
        {
            public string error;
        }
    }

    /// <summary>Server 回非 2xx 時拋出；Status 0 = 連不到 server</summary>
    public class ApiException : Exception
    {
        public int Status { get; }

        public ApiException(int status, string message) : base(message)
        {
            Status = status;
        }
    }
}
