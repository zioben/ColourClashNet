using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Writer of Amstrad CPC disk images (<c>.dsk</c>, CPCEMU standard format) in the AMSDOS DATA format:
    /// 40 tracks, 1 side, 9 sectors of 512 bytes (&amp;C1-&amp;C9), 1 KB blocks, 64 directory entries in blocks 0 and 1.
    /// <para/>The files are written as they are: a binary file must already hold its AMSDOS header
    /// (<see cref="Z80Export.AmsdosHeader"/>), a file without header is read by AMSDOS as ASCII text.
    /// </summary>
    public static class CpcDisk
    {
        /// <summary>Tracks of the image.</summary>
        public const int Tracks = 40;

        /// <summary>Sectors per track.</summary>
        public const int SectorsPerTrack = 9;

        /// <summary>Bytes per sector.</summary>
        public const int SectorSize = 512;

        /// <summary>ID of the first sector of a track in the DATA format.</summary>
        public const int FirstSectorId = 0xC1;

        const int HeaderSize = 256;
        const int TrackSize = HeaderSize + SectorsPerTrack * SectorSize;
        const int BlockSize = 1024;
        const int DirectoryBlocks = 2;
        const int DirectoryEntries = DirectoryBlocks * BlockSize / 32;
        const int TotalBlocks = Tracks * SectorsPerTrack * SectorSize / BlockSize;
        const int BlocksPerExtent = 16;
        const int RecordSize = 128;

        /// <summary>Size of the image.</summary>
        public const int ImageSize = HeaderSize + Tracks * TrackSize;

        /// <summary>Data blocks free on an empty disk (178 KB).</summary>
        public const int FreeBlocks = TotalBlocks - DirectoryBlocks;

        /// <summary>
        /// AMSDOS 8.3 name in upper case: letters, digits and <c>-_</c>, others removed or replaced by <c>-</c>;
        /// an empty name becomes <c>PICTURE</c>.
        /// </summary>
        public static string FileName(string name)
        {
            static string Clean(string text, int length)
            {
                var sb = new StringBuilder();
                foreach (var c in text.ToUpperInvariant())
                    if (c is >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_')
                        sb.Append(c);
                    else if (c != ' ' && sb.Length > 0 && sb[^1] != '-')
                        sb.Append('-');
                var cleaned = sb.ToString().Trim('-');
                return cleaned.Length > length ? cleaned[..length] : cleaned;
            }
            var baseName = Clean(Path.GetFileNameWithoutExtension(name), 8);
            var extension = Clean(Path.GetExtension(name).TrimStart('.'), 3);
            if (baseName.Length == 0)
                baseName = "PICTURE";
            return extension.Length > 0 ? $"{baseName}.{extension}" : baseName;
        }

        /// <summary>Offset in the image of the data of a logical sector (counted from track 0, sector &amp;C1).</summary>
        public static int OffsetOfSector(int logicalSector)
        {
            int track = logicalSector / SectorsPerTrack, sector = logicalSector % SectorsPerTrack;
            return HeaderSize + track * TrackSize + HeaderSize + sector * SectorSize;
        }

        /// <summary>
        /// Builds a disk image with the files in the given order (directory entries in the same order).
        /// </summary>
        /// <param name="files">Names (cleaned by <see cref="FileName"/>, unique) and contents of the files</param>
        /// <exception cref="ArgumentException">Duplicate names, too many files, or not enough room on the disk.</exception>
        public static byte[] Build(IReadOnlyList<(string Name, byte[] Content)> files)
        {
            var names = files.Select(f => FileName(f.Name)).ToList();
            if (names.Distinct().Count() != names.Count)
                throw new ArgumentException($"file names on the disk must be unique: {string.Join(", ", names)}");
            int blocksNeeded = files.Sum(f => Math.Max(1, (f.Content.Length + BlockSize - 1) / BlockSize));
            int entriesNeeded = files.Sum(f => Math.Max(1, (f.Content.Length + BlocksPerExtent * BlockSize - 1) / (BlocksPerExtent * BlockSize)));
            if (blocksNeeded > FreeBlocks || entriesNeeded > DirectoryEntries)
                throw new ArgumentException($"the files need {blocksNeeded} KB and {entriesNeeded} directory entries: a CPC DATA disk holds {FreeBlocks} KB and {DirectoryEntries} entries");

            var image = new byte[ImageSize];
            Encoding.ASCII.GetBytes("MV - CPCEMU Disk-File\r\nDisk-Info\r\n").CopyTo(image, 0);
            Encoding.ASCII.GetBytes("ColourClashNet").CopyTo(image, 0x22);
            image[0x30] = Tracks;
            image[0x31] = 1;
            image[0x32] = TrackSize & 0xFF;
            image[0x33] = TrackSize >> 8;
            for (int t = 0; t < Tracks; t++)
            {
                int track = HeaderSize + t * TrackSize;
                Encoding.ASCII.GetBytes("Track-Info\r\n").CopyTo(image, track);
                image[track + 0x10] = (byte)t;
                image[track + 0x14] = 2;                       // 512 bytes
                image[track + 0x15] = SectorsPerTrack;
                image[track + 0x16] = 0x4E;                    // gap 3
                image[track + 0x17] = 0xE5;                    // filler
                for (int s = 0; s < SectorsPerTrack; s++)
                {
                    int info = track + 0x18 + s * 8;
                    image[info] = (byte)t;                     // C
                    image[info + 2] = (byte)(FirstSectorId + s); // R
                    image[info + 3] = 2;                       // N
                }
                Array.Fill(image, (byte)0xE5, track + HeaderSize, SectorsPerTrack * SectorSize);
            }

            int nextBlock = DirectoryBlocks, nextEntry = 0;
            for (int f = 0; f < files.Count; f++)
            {
                var content = files[f].Content;
                var name = names[f];
                int dot = name.IndexOf('.');
                var baseName = dot < 0 ? name : name[..dot];
                var extension = dot < 0 ? "" : name[(dot + 1)..];
                int records = (content.Length + RecordSize - 1) / RecordSize;
                int extents = Math.Max(1, (records + BlocksPerExtent * BlockSize / RecordSize - 1) / (BlocksPerExtent * BlockSize / RecordSize));
                for (int x = 0; x < extents; x++)
                {
                    int entry = OffsetOfSector(nextEntry * 32 / SectorSize) + nextEntry * 32 % SectorSize;
                    nextEntry++;
                    image[entry] = 0;                          // user 0
                    for (int i = 0; i < 8; i++)
                        image[entry + 1 + i] = (byte)(i < baseName.Length ? baseName[i] : ' ');
                    for (int i = 0; i < 3; i++)
                        image[entry + 9 + i] = (byte)(i < extension.Length ? extension[i] : ' ');
                    image[entry + 12] = (byte)x;               // extent
                    image[entry + 13] = 0;
                    image[entry + 14] = 0;
                    int extentRecords = Math.Min(records - x * 128, 128);
                    image[entry + 15] = (byte)extentRecords;
                    for (int i = 16; i < 32; i++)
                        image[entry + i] = 0;
                    int blocks = (extentRecords * RecordSize + BlockSize - 1) / BlockSize;
                    for (int b = 0; b < blocks; b++)
                    {
                        int start = (x * BlocksPerExtent + b) * BlockSize;
                        image[entry + 16 + b] = (byte)nextBlock;
                        int length = Math.Min(BlockSize, content.Length - start);
                        int offset = OffsetOfSector(nextBlock * 2);
                        content.AsSpan(start, Math.Min(length, SectorSize)).CopyTo(image.AsSpan(offset));
                        if (length > SectorSize)
                            content.AsSpan(start + SectorSize, length - SectorSize).CopyTo(image.AsSpan(OffsetOfSector(nextBlock * 2 + 1)));
                        nextBlock++;
                    }
                }
            }
            return image;
        }

        /// <summary>
        /// Names (8.3), sizes in KB and contents of the files of an image, in directory order; the contents are whole
        /// 128 byte records (used by the tests).
        /// </summary>
        public static IReadOnlyList<(string Name, int Blocks, byte[] Content)> ReadFiles(byte[] image)
        {
            var files = new List<(string Name, int Blocks, List<byte> Content)>();
            for (int e = 0; e < DirectoryEntries; e++)
            {
                int entry = OffsetOfSector(e * 32 / SectorSize) + e * 32 % SectorSize;
                if (image[entry] == 0xE5)
                    continue;
                var baseName = Encoding.ASCII.GetString(image, entry + 1, 8).TrimEnd();
                var extension = Encoding.ASCII.GetString(image, entry + 9, 3).TrimEnd();
                var name = extension.Length > 0 ? $"{baseName}.{extension}" : baseName;
                int index = files.FindIndex(f => f.Name == name);
                if (index < 0)
                {
                    files.Add((name, 0, new List<byte>()));
                    index = files.Count - 1;
                }
                int records = image[entry + 15], blocks = 0;
                var content = files[index].Content;
                for (int b = 0; b < BlocksPerExtent && image[entry + 16 + b] != 0; b++, blocks++)
                {
                    int block = image[entry + 16 + b];
                    int bytes = Math.Min(BlockSize, records * RecordSize - b * BlockSize);
                    content.AddRange(image.AsSpan(OffsetOfSector(block * 2), Math.Min(bytes, SectorSize)).ToArray());
                    if (bytes > SectorSize)
                        content.AddRange(image.AsSpan(OffsetOfSector(block * 2 + 1), bytes - SectorSize).ToArray());
                }
                files[index] = (name, files[index].Blocks + blocks, content);
            }
            return files.Select(f => (f.Name, f.Blocks, f.Content.ToArray())).ToList();
        }
    }
}
