using GenCode128;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
namespace AspxMvc.Clases
{
    public class codigoBarra
    {
        public byte[] graficaBarra(string path, string texto)
        {
            System.Drawing.Image myimg = null;
            try
            {
                //aqui tengo la imagen
                myimg = Code128Rendering.MakeBarcodeImage(texto, 17, true);

                //int resolucion = Convert.ToInt32(myimg.HorizontalResolution);
                //resolucion = Convert.ToInt32(myimg.VerticalResolution );
                //int ancho = myimg.Width;
                //int alto = myimg.Height;
                myimg = Redimensionar(myimg, 1000, 1000, 1000);
                //envío a grabar en disco
                //myimg.Save(path, System.Drawing.Imaging.ImageFormat.Jpeg);
                //convierto en formato compatible crystal reports
                return Convertir_Imagen_Bytes(myimg);
            }
            catch
            {
                return null;
            }
        }
        private Image Redimensionar(Image Imagen, int Ancho, int Alto, int resolucion)
        {
            //Bitmap sera donde trabajaremos los cambios
            using (Bitmap imagenBitmap = new Bitmap(Ancho, Alto, PixelFormat.Format32bppRgb))
            {
                imagenBitmap.SetResolution(resolucion, resolucion);
                //Hacemos los cambios a ImagenBitmap usando a ImagenGraphics y la Imagen Original(Imagen)
                //ImagenBitmap se comporta como un objeto de referenciado
                using (Graphics imagenGraphics = Graphics.FromImage(imagenBitmap))
                {
                    imagenGraphics.DrawImage(Imagen, new Rectangle(0, 0, Ancho, Alto), new Rectangle(0, 0, Imagen.Width, Imagen.Height), GraphicsUnit.Pixel);
                    //todos los cambios hechos en imagenBitmap lo llevaremos un Image(Imagen) con nuevos datos a travez de un MemoryStream
                    MemoryStream imagenMemoryStream = new MemoryStream();
                    imagenBitmap.Save(imagenMemoryStream, ImageFormat.Jpeg);
                    Imagen = Image.FromStream(imagenMemoryStream);
                }
            }
            return Imagen;
        }
        public static byte[] Convertir_Imagen_Bytes(Image img)
        {
            string sTemp = Path.GetTempFileName();
            FileStream fs = new FileStream(sTemp, FileMode.OpenOrCreate, FileAccess.ReadWrite);
            img.Save(fs, System.Drawing.Imaging.ImageFormat.Png);
            fs.Position = 0;

            int imgLength = Convert.ToInt32(fs.Length);
            byte[] bytes = new byte[imgLength];
            fs.Read(bytes, 0, imgLength);
            fs.Close();
            return bytes;
        }

        public byte[] ConversionImagen(string nombrearchivo)
        {
            try
            {
                FileStream fs = new FileStream(nombrearchivo, FileMode.Open);

                // Declaramos un lector binario para pasar la imagen
                // a bytes
                BinaryReader br = new BinaryReader(fs);
                byte[] imagen = new byte[(int)fs.Length];
                br.Read(imagen, 0, (int)fs.Length);
                br.Close();
                fs.Close();
                return imagen;
            }
            catch
            {

            }
            return null;
            //Declaramos fs para poder abrir la imagen.

        }

    }
}