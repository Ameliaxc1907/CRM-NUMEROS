using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace TestScript
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Probando generador y lector BIFF8 nativo...");

            // Construir un archivo OLE2 BIFF8 en memoria
            byte[] biff8Bytes = CrearBiff8Minimo();
            Console.WriteLine("Tamaño archivo BIFF8 generado: " + biff8Bytes.Length + " bytes");

            // Leerlo con nuestro parser
            List<string> nombresHojas;
            var celdasPorHoja = ParsearBiff8Completo(biff8Bytes, out nombresHojas);
            Console.WriteLine("Hojas encontradas: " + string.Join(", ", nombresHojas));
            foreach (var kvp in celdasPorHoja)
            {
                Console.WriteLine("Hoja: " + kvp.Key + " (" + kvp.Value.Count + " filas)");
                foreach (var fila in kvp.Value)
                {
                    Console.WriteLine("  " + string.Join(" | ", fila));
                }
            }

            Console.WriteLine("Prueba BIFF8 exitosa.");
        }

        static byte[] CrearBiff8Minimo()
        {
            // Creamos el stream de Workbook
            var wb = new MemoryStream();
            using (var bw = new BinaryWriter(wb))
            {
                // BOF (Workbook)
                bw.Write((ushort)0x0809);
                bw.Write((ushort)16);
                bw.Write((ushort)0x0600); // BIFF8
                bw.Write((ushort)0x0005); // Workbook globals
                bw.Write((ushort)0x0DBB);
                bw.Write((ushort)0x07CC);
                bw.Write(0);
                bw.Write(0);

                // SST (Shared String Table)
                var sstData = new MemoryStream();
                using (var sstW = new BinaryWriter(sstData))
                {
                    sstW.Write((int)3); // Total strings
                    sstW.Write((int)3); // Unique strings
                    // String 0: "Fecha"
                    sstW.Write((ushort)5);
                    sstW.Write((byte)0); // Latin-1
                    sstW.Write(Encoding.Default.GetBytes("Fecha"));
                    // String 1: "Debe"
                    sstW.Write((ushort)4);
                    sstW.Write((byte)0);
                    sstW.Write(Encoding.Default.GetBytes("Debe"));
                    // String 2: "Haber"
                    sstW.Write((ushort)5);
                    sstW.Write((byte)0);
                    sstW.Write(Encoding.Default.GetBytes("Haber"));
                }
                byte[] sstBytes = sstData.ToArray();
                bw.Write((ushort)0x00FC);
                bw.Write((ushort)sstBytes.Length);
                bw.Write(sstBytes);

                // BOUNDSHEET
                bw.Write((ushort)0x0085);
                bw.Write((ushort)(8 + 5));
                bw.Write((uint)0); // Posición temporal BOF hoja
                bw.Write((byte)0); // visible
                bw.Write((byte)0); // worksheet
                bw.Write((byte)5); // name len
                bw.Write((byte)0); // latin1
                bw.Write(Encoding.Default.GetBytes("Mayor"));

                // EOF (Workbook globals)
                bw.Write((ushort)0x000A);
                bw.Write((ushort)0);

                // Actualizar offset del BOUNDSHEET
                long sheetBofPos = wb.Position;
                wb.Seek(28 + sstBytes.Length, SeekOrigin.Begin); // offset exacto a bofOffset en BOUNDSHEET
                bw.Write((uint)sheetBofPos);
                wb.Seek(sheetBofPos, SeekOrigin.Begin);

                // BOF (Worksheet)
                bw.Write((ushort)0x0809);
                bw.Write((ushort)16);
                bw.Write((ushort)0x0600);
                bw.Write((ushort)0x0010); // Worksheet
                bw.Write((ushort)0x0DBB);
                bw.Write((ushort)0x07CC);
                bw.Write(0);
                bw.Write(0);

                // Row 0 Col 0: LABELSST "Fecha" (idx 0)
                bw.Write((ushort)0x00FD);
                bw.Write((ushort)10);
                bw.Write((ushort)0); // row
                bw.Write((ushort)0); // col
                bw.Write((ushort)0); // xf
                bw.Write((uint)0);   // sst idx 0

                // Row 0 Col 1: LABELSST "Debe" (idx 1)
                bw.Write((ushort)0x00FD);
                bw.Write((ushort)10);
                bw.Write((ushort)0); // row
                bw.Write((ushort)1); // col
                bw.Write((ushort)0); // xf
                bw.Write((uint)1);   // sst idx 1

                // Row 1 Col 0: NUMBER 46000 (fecha excel o número)
                bw.Write((ushort)0x0203);
                bw.Write((ushort)14);
                bw.Write((ushort)1); // row 1
                bw.Write((ushort)0); // col 0
                bw.Write((ushort)0); // xf
                bw.Write((double)46023.0); // 01/01/2026

                // Row 1 Col 1: NUMBER 1663.92 (monto)
                bw.Write((ushort)0x0203);
                bw.Write((ushort)14);
                bw.Write((ushort)1); // row 1
                bw.Write((ushort)1); // col 1
                bw.Write((ushort)0); // xf
                bw.Write((double)1663.92);

                // EOF (Worksheet)
                bw.Write((ushort)0x000A);
                bw.Write((ushort)0);
            }

            byte[] wbStreamBytes = wb.ToArray();

            // Empaquetar en contenedor OLE2 CFBF
            return EmpaquetarEnOle2("Workbook", wbStreamBytes);
        }

        static byte[] EmpaquetarEnOle2(string streamName, byte[] streamBytes)
        {
            int sectorSize = 512;
            int numDataSectors = (streamBytes.Length + sectorSize - 1) / sectorSize;
            if (numDataSectors == 0) numDataSectors = 1;

            var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms))
            {
                // Header (512 bytes)
                bw.Write(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 });
                bw.Write(new byte[16]); // CLSID
                bw.Write((ushort)0x003E); // minor version
                bw.Write((ushort)0x0003); // major version 3 (512 byte sectors)
                bw.Write((ushort)0xFFFE); // byte order (little endian)
                bw.Write((ushort)9);      // sector shift = 9 (512)
                bw.Write((ushort)6);      // mini sector shift = 6 (64)
                bw.Write(new byte[6]);    // reserved
                bw.Write((int)0);         // num dir sectors
                bw.Write((int)1);         // num FAT sectors = 1
                bw.Write((int)numDataSectors); // first dir sector (después de datos)
                bw.Write((int)0);         // transaction signature
                bw.Write((int)4096);      // mini stream cutoff
                bw.Write((int)-2);        // first mini FAT sector (ENDOFCHAIN)
                bw.Write((int)0);         // num mini FAT sectors
                bw.Write((int)-2);        // first DIFAT sector
                bw.Write((int)0);         // num DIFAT sectors

                // Primer FAT sector ID = sector (numDataSectors + 1)
                int fatSectorIdx = numDataSectors + 1;
                bw.Write(fatSectorIdx);
                for (int i = 1; i < 109; i++) bw.Write((int)-1); // FREESECT

                // Sectores de datos
                bw.Write(streamBytes);
                int pad = (numDataSectors * sectorSize) - streamBytes.Length;
                if (pad > 0) bw.Write(new byte[pad]);

                // Sector de Directorio
                // Entrada 0: Root Entry
                bw.Write(CrearDirEntry("Root Entry", 5, -2, 0));
                // Entrada 1: streamName ("Workbook")
                bw.Write(CrearDirEntry(streamName, 2, 0, streamBytes.Length));
                // Entradas 2 y 3 vacías
                bw.Write(new byte[128 * 2]);

                // Sector FAT
                // Sectores 0 .. numDataSectors - 1: cadena de datos
                for (int i = 0; i < numDataSectors - 1; i++) bw.Write(i + 1);
                bw.Write((int)-2); // ENDOFCHAIN de stream
                bw.Write((int)-2); // ENDOFCHAIN del directorio
                bw.Write((int)-3); // FATSECT para sí mismo
                // Rellenar resto del sector FAT con FREESECT (-1)
                int fatRemaining = (sectorSize / 4) - (numDataSectors + 2);
                for (int i = 0; i < fatRemaining; i++) bw.Write((int)-1);
            }

            return ms.ToArray();
        }

        static byte[] CrearDirEntry(string name, byte type, int startSector, int size)
        {
            byte[] entry = new byte[128];
            byte[] nameBytes = Encoding.Unicode.GetBytes(name + "\0");
            Array.Copy(nameBytes, 0, entry, 0, Math.Min(64, nameBytes.Length));
            entry[64] = (byte)nameBytes.Length;
            entry[66] = type;
            BitConverter.GetBytes(startSector).CopyTo(entry, 116);
            BitConverter.GetBytes((long)size).CopyTo(entry, 120);
            return entry;
        }

        static Dictionary<string, List<string[]>> ParsearBiff8Completo(byte[] fileBytes, out List<string> nombresHojas)
        {
            nombresHojas = new List<string>();
            var resultado = new Dictionary<string, List<string[]>>();

            if (fileBytes == null || fileBytes.Length < 512) return resultado;

            // 1. Extraer stream "Workbook" o "Book" de OLE2
            byte[] wbBytes = ExtraerStreamOle2(fileBytes, "Workbook") ?? ExtraerStreamOle2(fileBytes, "Book");
            if (wbBytes == null || wbBytes.Length == 0) return resultado;

            // 2. Parsear BIFF8 global
            var sst = new List<string>();
            var hojas = new List<Tuple<string, uint>>();

            int offset = 0;
            while (offset + 4 <= wbBytes.Length)
            {
                ushort recType = BitConverter.ToUInt16(wbBytes, offset);
                ushort recLen = BitConverter.ToUInt16(wbBytes, offset + 2);
                offset += 4;
                if (offset + recLen > wbBytes.Length) break;

                if (recType == 0x00FC) // SST
                {
                    ParsearSst(wbBytes, offset, recLen, sst);
                }
                else if (recType == 0x0085 && recLen >= 8) // BOUNDSHEET
                {
                    uint bofOffset = BitConverter.ToUInt32(wbBytes, offset);
                    byte nameLen = wbBytes[offset + 6];
                    byte flags = wbBytes[offset + 7];
                    string sheetName = (flags & 1) == 0
                        ? Encoding.Default.GetString(wbBytes, offset + 8, nameLen)
                        : Encoding.Unicode.GetString(wbBytes, offset + 8, nameLen * 2);
                    hojas.Add(Tuple.Create(sheetName, bofOffset));
                    nombresHojas.Add(sheetName);
                }

                offset += recLen;
            }

            // 3. Parsear cada hoja de cálculo
            foreach (var h in hojas)
            {
                var celdas = new Dictionary<int, Dictionary<int, string>>();
                int cur = (int)h.Item2;
                bool enHoja = false;

                while (cur + 4 <= wbBytes.Length)
                {
                    ushort rType = BitConverter.ToUInt16(wbBytes, cur);
                    ushort rLen = BitConverter.ToUInt16(wbBytes, cur + 2);
                    cur += 4;
                    if (cur + rLen > wbBytes.Length) break;

                    if (rType == 0x0809) // BOF
                    {
                        enHoja = true;
                    }
                    else if (rType == 0x000A) // EOF
                    {
                        if (enHoja) break;
                    }
                    else if (enHoja)
                    {
                        if (rType == 0x00FD && rLen >= 10) // LABELSST
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            uint sstIdx = BitConverter.ToUInt32(wbBytes, cur + 6);
                            string txt = (sstIdx < sst.Count) ? sst[(int)sstIdx] : "";
                            SetCelda(celdas, row, col, txt);
                        }
                        else if (rType == 0x0204 && rLen >= 8) // LABEL
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            ushort strLen = BitConverter.ToUInt16(wbBytes, cur + 6);
                            byte flag = (rLen > 8) ? wbBytes[cur + 8] : (byte)0;
                            string txt = (flag & 1) == 0
                                ? Encoding.Default.GetString(wbBytes, cur + 9, Math.Min((int)strLen, rLen - 9))
                                : Encoding.Unicode.GetString(wbBytes, cur + 9, Math.Min((int)strLen * 2, rLen - 9));
                            SetCelda(celdas, row, col, txt);
                        }
                        else if (rType == 0x0203 && rLen >= 14) // NUMBER
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            double val = BitConverter.ToDouble(wbBytes, cur + 6);
                            SetCelda(celdas, row, col, FormatearValorNumerico(val));
                        }
                        else if (rType == 0x027E && rLen >= 10) // RK
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            uint rk = BitConverter.ToUInt32(wbBytes, cur + 6);
                            double val = DecodeRk(rk);
                            SetCelda(celdas, row, col, FormatearValorNumerico(val));
                        }
                        else if (rType == 0x00BD && rLen >= 6) // MULRK
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort firstCol = BitConverter.ToUInt16(wbBytes, cur + 2);
                            int numRk = (rLen - 6) / 6;
                            for (int i = 0; i < numRk; i++)
                            {
                                uint rk = BitConverter.ToUInt32(wbBytes, cur + 6 + (i * 6));
                                double val = DecodeRk(rk);
                                SetCelda(celdas, row, firstCol + i, FormatearValorNumerico(val));
                            }
                        }
                    }

                    cur += rLen;
                }

                // Convertir mapa de celdas a lista de filas
                var matrizHoja = new List<string[]>();
                if (celdas.Count > 0)
                {
                    int maxRow = celdas.Keys.Max();
                    int maxCol = celdas.Values.Max(r => r.Keys.Count > 0 ? r.Keys.Max() : 0);

                    for (int r = 0; r <= maxRow; r++)
                    {
                        var fila = new string[maxCol + 1];
                        if (celdas.ContainsKey(r))
                        {
                            foreach (var kvp in celdas[r])
                            {
                                fila[kvp.Key] = kvp.Value ?? "";
                            }
                        }
                        for (int c = 0; c <= maxCol; c++) if (fila[c] == null) fila[c] = "";
                        matrizHoja.Add(fila);
                    }
                }

                resultado[h.Item1] = matrizHoja;
            }

            return resultado;
        }

        static void SetCelda(Dictionary<int, Dictionary<int, string>> celdas, int row, int col, string val)
        {
            if (!celdas.ContainsKey(row)) celdas[row] = new Dictionary<int, string>();
            celdas[row][col] = val ?? "";
        }

        static string FormatearValorNumerico(double val)
        {
            // Si parece número de serie OADate de fecha (entre año 2000 y 2035: ~36526 a ~49310)
            if (val >= 36526 && val <= 50000 && Math.Abs(val - Math.Floor(val)) < 0.0001)
            {
                try
                {
                    DateTime dt = DateTime.FromOADate(val);
                    return dt.ToString("dd/MM/yyyy");
                }
                catch { }
            }
            return val.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        static double DecodeRk(uint rk)
        {
            bool isInt = (rk & 0x02) != 0;
            bool div100 = (rk & 0x01) != 0;
            double val;
            if (isInt)
            {
                int intVal = (int)(rk >> 2);
                if ((rk & 0x80000000) != 0) intVal |= unchecked((int)0xC0000000);
                val = intVal;
            }
            else
            {
                long rawBits = ((long)(rk & 0xFFFFFFFC)) << 32;
                val = BitConverter.Int64BitsToDouble(rawBits);
            }
            if (div100) val /= 100.0;
            return val;
        }

        static void ParsearSst(byte[] bytes, int offset, int len, List<string> sst)
        {
            if (len < 8) return;
            int totalStr = BitConverter.ToInt32(bytes, offset);
            int uniqueStr = BitConverter.ToInt32(bytes, offset + 4);
            int cur = offset + 8;
            int end = offset + len;

            for (int i = 0; i < uniqueStr && cur < end; i++)
            {
                if (cur + 3 > end) break;
                ushort charCount = BitConverter.ToUInt16(bytes, cur);
                byte flags = bytes[cur + 2];
                cur += 3;

                bool isUnicode = (flags & 0x01) != 0;
                bool hasRichText = (flags & 0x08) != 0;
                bool hasExt = (flags & 0x04) != 0;

                ushort rtRuns = 0;
                if (hasRichText)
                {
                    if (cur + 2 > end) break;
                    rtRuns = BitConverter.ToUInt16(bytes, cur);
                    cur += 2;
                }

                int extLen = 0;
                if (hasExt)
                {
                    if (cur + 4 > end) break;
                    extLen = BitConverter.ToInt32(bytes, cur);
                    cur += 4;
                }

                int byteLen = charCount * (isUnicode ? 2 : 1);
                if (cur + byteLen > end) byteLen = Math.Max(0, end - cur);

                string str = isUnicode
                    ? Encoding.Unicode.GetString(bytes, cur, byteLen)
                    : Encoding.Default.GetString(bytes, cur, byteLen);

                sst.Add(str);
                cur += byteLen + (rtRuns * 4) + extLen;
            }
        }

        static byte[] ExtraerStreamOle2(byte[] bytes, string targetName)
        {
            if (bytes == null || bytes.Length < 512) return null;
            ushort sectorShift = BitConverter.ToUInt16(bytes, 30);
            int sectorSize = 1 << sectorShift;
            int numFatSectors = BitConverter.ToInt32(bytes, 44);
            int firstDirSector = BitConverter.ToInt32(bytes, 48);

            // Leer sectores FAT
            var fatSectors = new List<int>();
            for (int i = 0; i < Math.Min(109, numFatSectors); i++)
            {
                int sec = BitConverter.ToInt32(bytes, 76 + (i * 4));
                if (sec >= 0) fatSectors.Add(sec);
            }

            int intsPerSector = sectorSize / 4;
            var fat = new List<int>();
            foreach (var sec in fatSectors)
            {
                int secOffset = 512 + (sec * sectorSize);
                if (secOffset + sectorSize > bytes.Length) break;
                for (int j = 0; j < intsPerSector; j++)
                {
                    fat.Add(BitConverter.ToInt32(bytes, secOffset + (j * 4)));
                }
            }

            // Seguir cadena de sectores del directorio
            var dirBytes = new List<byte>();
            int curDirSec = firstDirSector;
            while (curDirSec >= 0 && curDirSec < fat.Count && curDirSec != -2)
            {
                int secOffset = 512 + (curDirSec * sectorSize);
                if (secOffset + sectorSize > bytes.Length) break;
                byte[] chunk = new byte[sectorSize];
                Array.Copy(bytes, secOffset, chunk, 0, sectorSize);
                dirBytes.AddRange(chunk);
                curDirSec = fat[curDirSec];
            }

            // Buscar entrada de directorio
            int numEntries = dirBytes.Count / 128;
            for (int e = 0; e < numEntries; e++)
            {
                int eOffset = e * 128;
                ushort nameLen = BitConverter.ToUInt16(dirBytes.ToArray(), eOffset + 64);
                if (nameLen < 2) continue;

                string entryName = Encoding.Unicode.GetString(dirBytes.ToArray(), eOffset, Math.Min(64, nameLen - 2)).TrimEnd('\0');
                if (string.Equals(entryName, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    int startSec = BitConverter.ToInt32(dirBytes.ToArray(), eOffset + 116);
                    long streamLen = BitConverter.ToInt64(dirBytes.ToArray(), eOffset + 120);

                    var streamBytes = new List<byte>();
                    int curStreamSec = startSec;
                    while (curStreamSec >= 0 && curStreamSec < fat.Count && curStreamSec != -2 && streamBytes.Count < streamLen)
                    {
                        int secOffset = 512 + (curStreamSec * sectorSize);
                        if (secOffset + sectorSize > bytes.Length) break;
                        byte[] chunk = new byte[sectorSize];
                        Array.Copy(bytes, secOffset, chunk, 0, sectorSize);
                        streamBytes.AddRange(chunk);
                        curStreamSec = fat[curStreamSec];
                    }

                    if (streamBytes.Count > streamLen) streamBytes.RemoveRange((int)streamLen, (int)(streamBytes.Count - streamLen));
                    return streamBytes.ToArray();
                }
            }

            return null;
        }
    }
}
