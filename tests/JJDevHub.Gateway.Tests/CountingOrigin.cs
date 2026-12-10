using System.Net;
using System.Net.Sockets;
using System.Text;

using Microsoft.AspNetCore.Http;

namespace JJDevHub.Gateway.Tests
{
    public sealed class CountingOrigin : IDisposable
    {
        private readonly HttpListener _listener;

        private int _count;

        private string _lastPath = "";

        private CountingOrigin(HttpListener listener, string address)
        {
            _listener = listener;
            Address = address;
            _ = Task.Run(ListenAsync);
        }

        public string Address { get; }

        public int Count => Volatile.Read(ref _count);

        public string LastPath => Volatile.Read(ref _lastPath) ?? "";

        public static CountingOrigin Start()
        {
            var tcp = new TcpListener(IPAddress.Loopback, 0);
            tcp.Start();
            int port = ((IPEndPoint)tcp.LocalEndpoint).Port;
            tcp.Stop();
            string address = "http://127.0.0.1:" + port.ToString();
            var listener = new HttpListener();
            listener.Prefixes.Add(address + "/");
            listener.Start();
            return new CountingOrigin(listener, address);
        }

        public void Dispose()
        {
            _listener.Close();
        }

        private async Task ListenAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (HttpListenerException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                Volatile.Write(ref _lastPath, context.Request.Url?.AbsolutePath ?? "");
                Interlocked.Increment(ref _count);
                byte[] body = Encoding.UTF8.GetBytes("");
                context.Response.StatusCode = StatusCodes.Status204NoContent;
                context.Response.ContentLength64 = body.Length;
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.OutputStream.Close();
            }
        }
    }
}