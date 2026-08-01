using Com.Scm.Nas.App.Download;
using System.Net;

namespace Com.Scm.Nas.App.Download.Strategy
{
    /// <summary>
    /// FTP 下载策略
    /// 使用内置 FtpWebRequest 实现，支持匿名和账号密码认证。
    /// FTP 协议不支持 Range 多线程分片，采用单线程流式下载。
    /// </summary>
    public class FtpDownloadStrategy : IDownloadStrategy
    {
        public NasDownloadLinkType LinkType => NasDownloadLinkType.Ftp;

        public async Task DownloadAsync(NasAppDownloadTask task, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(task.FilePath);

            long existingSize = 0;
            if (File.Exists(task.FullPath))
            {
                try
                {
                    existingSize = new FileInfo(task.FullPath).Length;
                }
                catch { }
            }

            task.DownloadedSize = existingSize;

            try
            {
#pragma warning disable SYSLIB0014
                var sizeReq = (FtpWebRequest)WebRequest.Create(task.Url);
#pragma warning restore SYSLIB0014
                sizeReq.Method = WebRequestMethods.Ftp.GetFileSize;
                sizeReq.Credentials = !string.IsNullOrWhiteSpace(task.FtpUser) 
                    ? new NetworkCredential(task.FtpUser, task.FtpPassword ?? string.Empty) 
                    : new NetworkCredential("anonymous", "anonymous@nas");
                sizeReq.UseBinary = true;
                sizeReq.Timeout = 300000;
                sizeReq.ReadWriteTimeout = 300000;

                using var sizeResp = (FtpWebResponse)await Task.Factory.FromAsync(
                    sizeReq.BeginGetResponse, sizeReq.EndGetResponse, null);
                task.TotalSize = sizeResp.ContentLength;
            }
            catch
            {
                task.TotalSize = -1;
            }

            if (task.DownloadedSize >= task.TotalSize && task.TotalSize > 0)
            {
                return;
            }

#pragma warning disable SYSLIB0014
            var req = (FtpWebRequest)WebRequest.Create(task.Url);
#pragma warning restore SYSLIB0014
            req.Method = WebRequestMethods.Ftp.DownloadFile;
            req.Credentials = !string.IsNullOrWhiteSpace(task.FtpUser) 
                ? new NetworkCredential(task.FtpUser, task.FtpPassword ?? string.Empty) 
                : new NetworkCredential("anonymous", "anonymous@nas");
            req.UseBinary = true;
            req.UsePassive = true;
            req.Timeout = 300000;
            req.ReadWriteTimeout = 300000;

            if (existingSize > 0)
            {
                req.ContentOffset = existingSize;
            }

            using var resp = (FtpWebResponse)await Task.Factory.FromAsync(
                req.BeginGetResponse, req.EndGetResponse, null);

            var fileMode = existingSize > 0 ? FileMode.Append : FileMode.Create;
            using var ftpStream = resp.GetResponseStream();
            using var fileStream = new FileStream(task.FullPath, fileMode, FileAccess.Write, FileShare.None, 81920, true);

            var buffer = new byte[81920];
            int bytesRead;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                bytesRead = await ftpStream.ReadAsync(buffer, cancellationToken);
                if (bytesRead == 0) break;

                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                task.DownloadedSize += bytesRead;
                task.UpdateSpeed();
            }
        }
    }
}