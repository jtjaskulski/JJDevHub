using System.Net;
using System.Net.Sockets;
using System.Text;

using Microsoft.AspNetCore.Http;

namespace JJDevHub.Gateway.Tests
{
    public sealed class StreamingOrigin : IDisposable
    {
        private readonly HttpListener _listener;

        private readonly CancellationTokenSource _stopped = new();

        private int _completed;

        private StreamingOrigin(HttpListener listener, string address)
        {
            _listener = listener;
            Address = address;
            _ = Task.Run(() => ListenAsync(_stopped.Token));
        }

        public string Address { get; }

        public bool Completed => Volatile.Read(ref _completed) == 1;

        public static StreamingOrigin Start()
        {
            var tcp = new TcpListener(IPAddress.Loopback, 0);
            tcp.Start();
            int port = ((IPEndPoint)tcp.LocalEndpoint).Port;
            tcp.Stop();
            string address = "http://127.0.0.1:" + port.ToString();
            var listener = new HttpListener();
            listener.Prefixes.Add(address + "/");
            listener.Start();
            return new StreamingOrigin(listener, address);
        }

        public void Dispose()
        {
            _stopped.Cancel();
            _listener.Close();
        }

        private async Task ListenAsync(CancellationToken cancellationToken)
        {
            while (_listener.IsListening && !cancellationToken.IsCancellationRequested)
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

                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/event-stream";
                context.Response.SendChunked = true;
                byte[] body = Encoding.UTF8.GetBytes("event: inquiry\ndata: {\"kind\":\"recruiter\"}\n\n");
                try
                {
                    await context.Response.OutputStream.WriteAsync(body, cancellationToken);
                    await context.Response.OutputStream.FlushAsync(cancellationToken);
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                }
                catch (HttpListenerException)
                {
                }
                catch (ObjectDisposedException)
                {
                }

                Volatile.Write(ref _completed, 1);
                try
                {
                    context.Response.OutputStream.Close();
                }
                catch (HttpListenerException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }
    }
}
