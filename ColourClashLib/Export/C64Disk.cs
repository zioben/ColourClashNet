using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Writer of 1541 disk images (<c>.d64</c>, 35 tracks, 174848 bytes, no error bytes) holding program files.
    /// <para/>The first file is the one loaded by <c>LOAD"*",8</c> and by the autostart of the emulators.
    /// </summary>
    public static class C64Disk
    {
        /// <summary>Size of a 35 track image without error bytes.</summary>
        public const int ImageSize = 174848;

        const int DirectoryTrack = 18;
        const int Tracks = 35;
        const int Interleave = 10;
        const int EntriesPerSector = 8;

        /// <summary>Sectors of a track (1 based): 21, 19, 18 or 17 with the speed zone.</summary>
        public static int SectorsOf(int track) => track <= 17 ? 21 : track <= 24 ? 19 : track <= 30 ? 18 : 17;

        /// <summary>Offset of a sector in the image.</summary>
        public static int OffsetOf(int track, int sector)
        {
            int offset = 0;
            for (int t = 1; t < track; t++)
                offset += SectorsOf(t) * 256;
            return offset + sector * 256;
        }

        /// <summary>
        /// Name for the directory: upper case letters, digits, space and <c>-.+</c>, others become <c>-</c>; at most 16 characters.
        /// </summary>
        public static string FileName(string name)
        {
            var sb = new StringBuilder();
            foreach (var c in name.ToUpperInvariant())
                sb.Append(c is >= 'A' and <= 'Z' or >= '0' and <= '9' or ' ' or '-' or '.' or '+' ? c : '-');
            var text = sb.ToString().Trim();
            if (text.Length == 0)
                text = "PICTURE";
            return text.Length > 16 ? text[..16] : text;
        }

        /// <summary>
        /// Builds a disk image with the program files in the given order (contents with their load address, as a <c>.prg</c>).
        /// </summary>
        /// <param name="diskName">Name of the disk, cleaned by <see cref="FileName"/></param>
        /// <param name="files">Names (cleaned by <see cref="FileName"/>, unique) and contents of the files</param>
        /// <exception cref="ArgumentException">Too many files, duplicate names, or not enough room on the disk.</exception>
        public static byte[] Build(string diskName, IReadOnlyList<(string Name, byte[] Content)> files)
        {
            if (files.Count > 18 * EntriesPerSector)
                throw new ArgumentException($"a 1541 disk holds at most {18 * EntriesPerSector} files");
            var names = files.Select(f => FileName(f.Name)).ToList();
            if (names.Distinct().Count() != names.Count)
                throw new ArgumentException($"file names on the disk must be unique: {string.Join(", ", names)}");

            var image = new byte[ImageSize];
            var used = new bool[Tracks + 1][];
            for (int t = 1; t <= Tracks; t++)
                used[t] = new bool[SectorsOf(t)];
            used[DirectoryTrack][0] = true;

            // Directory sectors: 18/1, then 18/4, 18/7... as the 1541 DOS does (interleave 3)
            int directorySectors = Math.Max(1, (files.Count + EntriesPerSector - 1) / EntriesPerSector);
            var directory = new List<int>();
            for (int i = 0, sector = 1; i < directorySectors; i++)
            {
                while (used[DirectoryTrack][sector])
                    sector = (sector + 1) % SectorsOf(DirectoryTrack);
                used[DirectoryTrack][sector] = true;
                directory.Add(sector);
                sector = (sector + 3) % SectorsOf(DirectoryTrack);
            }
            for (int i = 0; i < directory.Count; i++)
            {
                int offset = OffsetOf(DirectoryTrack, directory[i]);
                bool last = i == directory.Count - 1;
                image[offset] = (byte)(last ? 0 : DirectoryTrack);
                image[offset + 1] = (byte)(last ? 0xFF : directory[i + 1]);
            }

            // Files: tracks 17 down to 1, then 19 up to 35, sectors with interleave 10 (as the 1541 DOS does)
            var trackOrder = Enumerable.Range(1, DirectoryTrack - 1).Reverse().Concat(Enumerable.Range(DirectoryTrack + 1, Tracks - DirectoryTrack)).ToList();
            int trackIndex = 0, nextSector = 0;
            (int Track, int Sector) Allocate()
            {
                while (trackIndex < trackOrder.Count)
                {
                    var free = used[trackOrder[trackIndex]];
                    for (int i = 0; i < free.Length; i++)
                    {
                        int sector = (nextSector + i) % free.Length;
                        if (!free[sector])
                        {
                            free[sector] = true;
                            nextSector = (sector + Interleave) % free.Length;
                            return (trackOrder[trackIndex], sector);
                        }
                    }
                    trackIndex++;
                    nextSector = 0;
                }
                throw new ArgumentException("the files do not fit on a 1541 disk");
            }

            for (int f = 0; f < files.Count; f++)
            {
                var content = files[f].Content;
                int blocks = Math.Max(1, (content.Length + 253) / 254);
                var chain = Enumerable.Range(0, blocks).Select(_ => Allocate()).ToList();
                for (int b = 0; b < blocks; b++)
                {
                    int offset = OffsetOf(chain[b].Track, chain[b].Sector);
                    int length = Math.Min(254, content.Length - b * 254);
                    Array.Copy(content, b * 254, image, offset + 2, length);
                    if (b < blocks - 1)
                    {
                        image[offset] = (byte)chain[b + 1].Track;
                        image[offset + 1] = (byte)chain[b + 1].Sector;
                    }
                    else
                    {
                        image[offset] = 0;
                        image[offset + 1] = (byte)(length + 1);  // index of the last byte used
                    }
                }
                int entry = OffsetOf(DirectoryTrack, directory[f / EntriesPerSector]) + (f % EntriesPerSector) * 32;
                image[entry + 2] = 0x82;                         // PRG, closed
                image[entry + 3] = (byte)chain[0].Track;
                image[entry + 4] = (byte)chain[0].Sector;
                WritePadded(image, entry + 5, names[f], 16);
                image[entry + 30] = (byte)(blocks & 0xFF);
                image[entry + 31] = (byte)(blocks >> 8);
            }

            // BAM at 18/0
            int bam = OffsetOf(DirectoryTrack, 0);
            image[bam] = DirectoryTrack;
            image[bam + 1] = (byte)directory[0];
            image[bam + 2] = 0x41;                               // DOS version 'A'
            for (int t = 1; t <= Tracks; t++)
            {
                int entry = bam + 4 * t;
                uint bits = 0;
                for (int s = 0; s < used[t].Length; s++)
                    if (!used[t][s])
                        bits |= 1u << s;
                image[entry] = (byte)used[t].Count(u => !u);
                image[entry + 1] = (byte)(bits & 0xFF);
                image[entry + 2] = (byte)((bits >> 8) & 0xFF);
                image[entry + 3] = (byte)((bits >> 16) & 0xFF);
            }
            WritePadded(image, bam + 0x90, FileName(diskName), 16);
            image[bam + 0xA0] = 0xA0;
            image[bam + 0xA1] = 0xA0;
            image[bam + 0xA2] = (byte)'C';                       // disk id
            image[bam + 0xA3] = (byte)'C';
            image[bam + 0xA4] = 0xA0;
            image[bam + 0xA5] = (byte)'2';                       // DOS type "2A"
            image[bam + 0xA6] = (byte)'A';
            for (int i = 0xA7; i <= 0xAA; i++)
                image[bam + i] = 0xA0;
            return image;
        }

        /// <summary>Names, sizes in blocks and contents of the files in the directory of an image (used by the tests).</summary>
        public static IReadOnlyList<(string Name, int Blocks, byte[] Content)> ReadFiles(byte[] image)
        {
            var result = new List<(string, int, byte[])>();
            int track = DirectoryTrack, sector = image[OffsetOf(DirectoryTrack, 0) + 1];
            var visited = new HashSet<(int, int)>();
            while (track != 0 && visited.Add((track, sector)))
            {
                int offset = OffsetOf(track, sector);
                for (int e = 0; e < EntriesPerSector; e++)
                {
                    int entry = offset + e * 32;
                    if (image[entry + 2] == 0)
                        continue;
                    var name = new string(image.AsSpan(entry + 5, 16).ToArray().TakeWhile(b => b != 0xA0).Select(b => (char)b).ToArray());
                    result.Add((name, image[entry + 30] | (image[entry + 31] << 8), ReadChain(image, image[entry + 3], image[entry + 4])));
                }
                (track, sector) = (image[offset], image[offset + 1]);
            }
            return result;
        }

        static byte[] ReadChain(byte[] image, int track, int sector)
        {
            var bytes = new List<byte>();
            var visited = new HashSet<(int, int)>();
            while (track != 0 && visited.Add((track, sector)))
            {
                int offset = OffsetOf(track, sector);
                int next = image[offset], link = image[offset + 1];
                bytes.AddRange(image.AsSpan(offset + 2, next == 0 ? link - 1 : 254).ToArray());
                (track, sector) = (next, link);
            }
            return bytes.ToArray();
        }

        static void WritePadded(byte[] image, int offset, string text, int length)
        {
            for (int i = 0; i < length; i++)
                image[offset + i] = i < text.Length ? (byte)text[i] : (byte)0xA0;
        }
    }
}
