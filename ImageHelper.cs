using System.IO;
using System.Windows.Media.Imaging;

namespace Grafics
{
    public static class ImageHelper
    {
        public static void Save(WriteableBitmap bmp, string path)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            {
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(bmp));
                enc.Save(fs);
            }
        }
    }
}
//ImageHelper.cs