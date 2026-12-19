using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.Data.Pdf;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

static class Vision {
    static async Task<InMemoryRandomAccessStream> Stream(byte[] bytes,CancellationToken token) {
        var stream=new InMemoryRandomAccessStream();
        try {
            using var writer=new DataWriter(stream);
            writer.WriteBytes(bytes);
            await writer.StoreAsync().AsTask(token);
            writer.DetachStream();
            stream.Seek(0);
            return stream;
        } catch { stream.Dispose(); throw; }
    }
    static async Task<OcrResult> Recognize(IRandomAccessStream input,CancellationToken token) {
        var engine=OcrEngine.TryCreateFromUserProfileLanguages();
        if(engine==null) throw new InvalidDataException("Instale o reconhecimento de texto do seu idioma nas configurações do Windows.");
        input.Seek(0);
        var decoder=await BitmapDecoder.CreateAsync(input).AsTask(token);
        if(Math.Max(decoder.PixelWidth,decoder.PixelHeight)>OcrEngine.MaxImageDimension)
            throw new InvalidDataException("Imagem grande demais para o OCR do Windows.");
        using var bitmap=await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied).AsTask(token);
        return await engine.RecognizeAsync(bitmap).AsTask(token);
    }
    internal static async Task<System.Drawing.Point?> Locate(byte[] bytes,string word,System.Drawing.Rectangle area,CancellationToken token) {
        using var stream=await Stream(bytes,token);
        var result=await Recognize(stream,token);
        var found=result.Lines.SelectMany(l=>l.Words).Where(w=>w.Text.Trim('.',',',':').Equals(word,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        if(found.Length!=1) return null;
        var box=found[0].BoundingRect;
        using var image=System.Drawing.Image.FromStream(new MemoryStream(bytes));
        return new System.Drawing.Point(area.Left+(int)((box.X+box.Width/2)*area.Width/image.Width),
            area.Top+(int)((box.Y+box.Height/2)*area.Height/image.Height));
    }
    internal static async Task<string> Read(byte[] bytes,CancellationToken token,bool pdf=false) {
        try {
            using var stream=await Stream(bytes,token);
            if(!pdf) return (await Recognize(stream,token)).Text;
            var document=await PdfDocument.LoadFromStreamAsync(stream).AsTask(token);
            using var page=document.GetPage(0);
            using var image=new InMemoryRandomAccessStream();
            if(page.Size.Width<1 || page.Size.Height<1) throw new InvalidDataException("Página inválida.");
            double scale=1800/Math.Max(page.Size.Width,page.Size.Height);
            await page.RenderToStreamAsync(image,new PdfPageRenderOptions {
                DestinationWidth=(uint)(page.Size.Width*scale),DestinationHeight=(uint)(page.Size.Height*scale)
            }).AsTask(token);
            return "Primeira página. "+(await Recognize(image,token)).Text;
        } catch(Exception e) when(e is not (OperationCanceledException or InvalidDataException)) {
            throw new InvalidDataException("O OCR local não está disponível para esta imagem ou instalação do Windows.");
        }
    }
}
