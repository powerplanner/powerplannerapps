using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.Helpers;
using PowerPlannerAppDataLibrary.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.SyncLayer
{
    internal class FileUploader
    {
        public static async Task UploadFileAsync(AccountDataItem account, byte[] bytes, string fileName, IProgress<Tuple<long, long>> percentProgress, CancellationToken cancellationToken)
        {
            using (Stream stream = new MemoryStream(bytes))
            {
                await UploadFileAsync(account, stream, fileName, percentProgress, cancellationToken);
            }
        }

        public static async Task UploadFileAsync(AccountDataItem account, Stream stream, string fileName, IProgress<Tuple<long, long>> percentProgress, CancellationToken cancellationToken)
        {
            // https://stackoverflow.com/questions/16416601/c-sharp-httpclient-4-5-multipart-form-data-upload
            using (var client = new HttpClient())
            {
                using (var content = new MultipartFormDataContent())
                {
                    HeadersHelper.SetLoginCredentials(content.Headers, account);
                    HeadersHelper.SetApiKey(content.Headers);

                    var streamContent = new StreamContent(new ProgressStream(stream, (sentBytes, totalBytes) =>
                    {
                        percentProgress.Report(Tuple.Create(sentBytes, totalBytes));
                    }));

                    DateTime lastSent = DateTime.MinValue;
                    DateTime uploadStartTime = DateTime.Now;

                    content.Add(streamContent, "image", fileName);

                    using (var message = await client.PostAsync(Website.UploadApiUrl + "UploadImageMultiPart", content, cancellationToken))
                    {
                        message.EnsureSuccessStatusCode();

                        using (var responseStream = await message.Content.ReadAsStreamAsync())
                        {
                            using (var responseReader = new StreamReader(responseStream))
                            {
                                var resp = PowerPlannerJson.Deserialize<PowerPlannerSending.UploadImageResponse>(responseReader.ReadToEnd());
                                if (resp.Error != null)
                                {
                                    throw new Exception(resp.Error);
                                }
                            }
                        }
                    }
                }
            }
        }

        public delegate void ProgressDelegate(long sentBytes, long totalBytes);

        private class ProgressStream : Stream
        {
            private Stream _stream;
            private long _totalBytes;
            private ProgressDelegate _progress;
            public ProgressStream(Stream stream, ProgressDelegate progress)
            {
                _stream = stream;
                _totalBytes = stream.Length;
                _progress = progress;
            }

            public override bool CanRead => _stream.CanRead;

            public override bool CanSeek => _stream.CanSeek;

            public override bool CanWrite => _stream.CanWrite;

            public override long Length => _stream.Length;

            public override long Position { get => _stream.Position; set => _stream.Position = value; }

            public override void Flush()
            {
                _stream.Flush();
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                var sentBytes = _stream.Position;
                var readCount = _stream.Read(buffer, offset, count);
                if (readCount > 0)
                {
                    _progress(sentBytes + readCount, _totalBytes);
                }
                return readCount;
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                return _stream.Seek(offset, origin);
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }
        }
    }
}
