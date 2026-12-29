using ColourClashNet.Export.Viewers;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Amiga 880 KB floppy disk images (<c>.adf</c>, 1760 blocks of 512 bytes) and the boot disk viewer: a boot block that
    /// reads a copper list and the bitplanes from the disk and shows them, with no assembler and no Workbench needed.
    /// <para/>
    /// The disk is also a valid, empty OFS volume (root block 880, bitmap block 881) whose bitmap marks the data
    /// blocks as used, so AmigaDOS and the disk tools accept it.
    /// </summary>
    public static class AmigaDisk
    {
        /// <summary>Bytes in a block.</summary>
        public const int BlockSize = 512;

        /// <summary>Blocks on a double density disk (80 cylinders, 2 heads, 11 sectors).</summary>
        public const int Blocks = 1760;

        /// <summary>Root block of the volume (the middle of the disk).</summary>
        public const int RootBlock = 880;

        /// <summary>First block after the boot block, where the viewer data starts.</summary>
        public const int FirstDataBlock = 2;

        // Offsets of the parameters in the boot block (see BootSource)
        const int ParamDataSize = 14, ParamPlanesOffset = 18, ParamPlaneStep = 22, ParamPlaneCount = 26, ParamCopperPlanes = 28;

        /// <summary>
        /// Source of the boot block (vasm / AsmOne Motorola syntax); <see cref="BootCode"/> holds its assembled bytes.
        /// <para/>
        /// Exec runs the code at offset 12 with <c>a6</c> = ExecBase and <c>a1</c> = the trackdisk request.
        /// </summary>
        public const string BootSource = """
            ; ColourClashNet Amiga boot block viewer (OCS/ECS and AGA: the copper list sets the display registers).
            ; Exec runs the boot block at offset 12 with a6 = ExecBase and a1 = the trackdisk IOStdReq.
            ; The tool fills the parameters, then writes the data (copper list, then the bitplanes) from disk offset 1024.
            ; The code allocates chip RAM, reads the data, writes the bitplane pointers in the copper list and starts it;
            ; the left mouse button restores the system copper list, frees the memory and goes on with the AmigaDOS boot.
            ; Assemble with vasm: vasmm68k_mot -Fbin -no-opt -o boot.bin boot.s

            	dc.b	"DOS",0
            	dc.l	0			; checksum, written by the tool
            	dc.l	880			; root block
            boot:
            	bra.s	start
            datasize:	dc.l	0		; bytes to read from offset 1024 (multiple of 512)
            planesoffset:	dc.l	0		; first bitplane, from the start of the data
            planestep:	dc.l	0		; from a bitplane to the next one
            planecount:	dc.w	0		; bitplanes - 1
            copplanes:	dc.w	0		; BPL1PTH move of the copper list, from the start of the data

            start:
            	movem.l	d2-d7/a2-a6,-(sp)
            	move.l	a1,a4			; trackdisk request
            	move.l	datasize(pc),d0
            	move.l	#$10002,d1		; MEMF_CHIP | MEMF_CLEAR
            	jsr	-198(a6)		; AllocMem
            	tst.l	d0
            	beq	boot_dos
            	move.l	d0,a3			; data: copper list, bitplanes
            	move.l	a4,a1
            	move.w	#2,28(a1)		; io_Command = CMD_READ
            	move.l	datasize(pc),36(a1)	; io_Length
            	move.l	a3,40(a1)		; io_Data
            	move.l	#1024,44(a1)		; io_Offset
            	jsr	-456(a6)		; DoIO
            	move.b	31(a4),d2		; io_Error
            	move.l	a4,a1
            	move.w	#9,28(a1)		; io_Command = TD_MOTOR
            	clr.l	36(a1)			; motor off
            	jsr	-456(a6)		; DoIO
            	tst.b	d2
            	bne	free_data
            	move.l	a3,d0			; bitplane pointers in the copper list
            	add.l	planesoffset(pc),d0
            	move.l	a3,a0
            	add.w	copplanes(pc),a0
            	move.w	planecount(pc),d1
            planes:
            	swap	d0
            	move.w	d0,2(a0)
            	swap	d0
            	move.w	d0,6(a0)
            	add.l	planestep(pc),d0
            	addq.l	#8,a0
            	dbf	d1,planes
            	jsr	-132(a6)		; Forbid
            	lea	$dff000,a5
            	move.w	#$0020,$96(a5)		; DMACON: sprites off
            	move.l	a3,$80(a5)		; COP1LC
            	move.w	d0,$88(a5)		; COPJMP1
            	move.w	#$8380,$96(a5)		; DMACON: bitplanes and copper on
            wait_press:
            	btst	#6,$bfe001		; left mouse button
            	bne.s	wait_press
            wait_release:
            	btst	#6,$bfe001
            	beq.s	wait_release
            	lea	gfxname(pc),a1
            	moveq	#0,d0
            	jsr	-552(a6)		; OpenLibrary
            	tst.l	d0
            	beq.s	restored
            	move.l	d0,a1
            	move.l	38(a1),$80(a5)		; system copper list (gb_copinit)
            	move.w	d0,$88(a5)		; COPJMP1
            	jsr	-414(a6)		; CloseLibrary
            restored:
            	move.w	#$8020,$96(a5)		; DMACON: sprites on
            	jsr	-138(a6)		; Permit
            free_data:
            	move.l	a3,a1
            	move.l	datasize(pc),d0
            	jsr	-210(a6)		; FreeMem
            boot_dos:
            	lea	dosname(pc),a1
            	jsr	-96(a6)			; FindResident
            	movem.l	(sp)+,d2-d7/a2-a6
            	tst.l	d0
            	beq.s	no_dos
            	move.l	d0,a0
            	move.l	22(a0),a0		; rt_Init
            	moveq	#0,d0
            	rts
            no_dos:
            	moveq	#-1,d0
            	rts

            gfxname:	dc.b	"graphics.library",0
            dosname:	dc.b	"dos.library",0
            	even
            """;

        /// <summary>
        /// The boot block code assembled from <see cref="BootSource"/> (<c>vasmm68k_mot -Fbin -no-opt</c>), parameters at zero.
        /// </summary>
        public static ReadOnlySpan<byte> BootCode => new byte[]
        {
            0x44, 0x4F, 0x53, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0x70, 0x60, 0x10, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x48, 0xE7,
            0x3F, 0x3E, 0x28, 0x49, 0x20, 0x3A, 0xFF, 0xE8, 0x22, 0x3C, 0x00, 0x01, 0x00, 0x02, 0x4E, 0xAE,
            0xFF, 0x3A, 0x4A, 0x80, 0x67, 0x00, 0x00, 0xC6, 0x26, 0x40, 0x22, 0x4C, 0x33, 0x7C, 0x00, 0x02,
            0x00, 0x1C, 0x23, 0x7A, 0xFF, 0xCA, 0x00, 0x24, 0x23, 0x4B, 0x00, 0x28, 0x23, 0x7C, 0x00, 0x00,
            0x04, 0x00, 0x00, 0x2C, 0x4E, 0xAE, 0xFE, 0x38, 0x14, 0x2C, 0x00, 0x1F, 0x22, 0x4C, 0x33, 0x7C,
            0x00, 0x09, 0x00, 0x1C, 0x42, 0xA9, 0x00, 0x24, 0x4E, 0xAE, 0xFE, 0x38, 0x4A, 0x02, 0x66, 0x00,
            0x00, 0x82, 0x20, 0x0B, 0xD0, 0xBA, 0xFF, 0x9C, 0x20, 0x4B, 0xD0, 0xFA, 0xFF, 0xA0, 0x32, 0x3A,
            0xFF, 0x9A, 0x48, 0x40, 0x31, 0x40, 0x00, 0x02, 0x48, 0x40, 0x31, 0x40, 0x00, 0x06, 0xD0, 0xBA,
            0xFF, 0x86, 0x50, 0x88, 0x51, 0xC9, 0xFF, 0xEC, 0x4E, 0xAE, 0xFF, 0x7C, 0x4B, 0xF9, 0x00, 0xDF,
            0xF0, 0x00, 0x3B, 0x7C, 0x00, 0x20, 0x00, 0x96, 0x2B, 0x4B, 0x00, 0x80, 0x3B, 0x40, 0x00, 0x88,
            0x3B, 0x7C, 0x83, 0x80, 0x00, 0x96, 0x08, 0x39, 0x00, 0x06, 0x00, 0xBF, 0xE0, 0x01, 0x66, 0xF6,
            0x08, 0x39, 0x00, 0x06, 0x00, 0xBF, 0xE0, 0x01, 0x67, 0xF6, 0x43, 0xFA, 0x00, 0x4E, 0x70, 0x00,
            0x4E, 0xAE, 0xFD, 0xD8, 0x4A, 0x80, 0x67, 0x10, 0x22, 0x40, 0x2B, 0x69, 0x00, 0x26, 0x00, 0x80,
            0x3B, 0x40, 0x00, 0x88, 0x4E, 0xAE, 0xFE, 0x62, 0x3B, 0x7C, 0x80, 0x20, 0x00, 0x96, 0x4E, 0xAE,
            0xFF, 0x76, 0x22, 0x4B, 0x20, 0x3A, 0xFF, 0x18, 0x4E, 0xAE, 0xFF, 0x2E, 0x43, 0xFA, 0x00, 0x2D,
            0x4E, 0xAE, 0xFF, 0xA0, 0x4C, 0xDF, 0x7C, 0xFC, 0x4A, 0x80, 0x67, 0x0A, 0x20, 0x40, 0x20, 0x68,
            0x00, 0x16, 0x70, 0x00, 0x4E, 0x75, 0x70, 0xFF, 0x4E, 0x75, 0x67, 0x72, 0x61, 0x70, 0x68, 0x69,
            0x63, 0x73, 0x2E, 0x6C, 0x69, 0x62, 0x72, 0x61, 0x72, 0x79, 0x00, 0x64, 0x6F, 0x73, 0x2E, 0x6C,
            0x69, 0x62, 0x72, 0x61, 0x72, 0x79, 0x00, 0x00,
        };

        static void PutLong(byte[] data, int offset, uint value)
        {
            data[offset] = (byte)(value >> 24);
            data[offset + 1] = (byte)(value >> 16);
            data[offset + 2] = (byte)(value >> 8);
            data[offset + 3] = (byte)value;
        }

        static void PutWord(byte[] data, int offset, int value)
        {
            data[offset] = (byte)(value >> 8);
            data[offset + 1] = (byte)value;
        }

        static uint GetLong(byte[] data, int offset) =>
            ((uint)data[offset] << 24) | ((uint)data[offset + 1] << 16) | ((uint)data[offset + 2] << 8) | data[offset + 3];

        /// <summary>
        /// Boot block checksum: the 256 longs of the two blocks added with the carry back in, then inverted
        /// (the long at offset 4 is taken as 0).
        /// </summary>
        public static uint BootChecksum(byte[] disk)
        {
            uint sum = 0;
            for (int i = 0; i < 2 * BlockSize; i += 4)
            {
                if (i == 4)
                    continue;
                uint previous = sum;
                sum += GetLong(disk, i);
                if (sum < previous)
                    sum++;
            }
            return ~sum;
        }

        /// <summary>
        /// Checksum of a file system block: minus the sum of its longs (the long at <paramref name="checksumOffset"/> taken as 0).
        /// </summary>
        static uint BlockChecksum(byte[] disk, int block, int checksumOffset)
        {
            int start = block * BlockSize;
            uint sum = 0;
            for (int i = 0; i < BlockSize; i += 4)
                if (i != checksumOffset)
                    sum += GetLong(disk, start + i);
            return (uint)-(int)sum;
        }

        /// <summary>
        /// Volume name from a file name: letters, digits, space, '-' and '_', at most 30 characters; "ColourClash" when empty.
        /// </summary>
        public static string VolumeName(string fileName)
        {
            var name = new string(Path.GetFileNameWithoutExtension(fileName).Where(c => c < 128 && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '_')).ToArray()).Trim();
            if (name.Length > 30)
                name = name[..30];
            return name.Length == 0 ? "ColourClash" : name;
        }

        /// <summary>
        /// Builds an 880 KB disk: the boot block (<paramref name="bootBlock"/>, at most 1024 bytes, checksum written here),
        /// <paramref name="data"/> from block 2, and an empty OFS volume whose bitmap marks the data blocks as used.
        /// </summary>
        /// <exception cref="ArgumentException">The boot block or the data do not fit.</exception>
        public static byte[] Create(string volumeName, ReadOnlySpan<byte> bootBlock, ReadOnlySpan<byte> data, DateTime? date = null)
        {
            if (bootBlock.Length > 2 * BlockSize)
                throw new ArgumentException($"the boot block is {bootBlock.Length} bytes, the limit is {2 * BlockSize}");
            int dataBlocks = (data.Length + BlockSize - 1) / BlockSize;
            if (FirstDataBlock + dataBlocks > RootBlock)
                throw new ArgumentException($"the data needs {dataBlocks} blocks, the limit is {RootBlock - FirstDataBlock}");
            var disk = new byte[Blocks * BlockSize];
            bootBlock.CopyTo(disk);
            data.CopyTo(disk.AsSpan(FirstDataBlock * BlockSize));

            // Root block (OFS): header type 2, hash table size 72, bitmap valid, bitmap page 881, secondary type 1
            int root = RootBlock * BlockSize;
            var when = date ?? DateTime.Now;
            var days = (int)(when.Date - new DateTime(1978, 1, 1)).TotalDays;
            int minutes = when.Hour * 60 + when.Minute, ticks = when.Second * 50;
            PutLong(disk, root, 2);
            PutLong(disk, root + 12, 72);
            PutLong(disk, root + 0x138, 0xFFFFFFFF);
            PutLong(disk, root + 0x13C, RootBlock + 1);
            foreach (int offset in new[] { 0x1A4, 0x1D8, 0x1E4 })
            {
                PutLong(disk, root + offset, (uint)days);
                PutLong(disk, root + offset + 4, (uint)minutes);
                PutLong(disk, root + offset + 8, (uint)ticks);
            }
            var name = Encoding.ASCII.GetBytes(volumeName.Length > 30 ? volumeName[..30] : volumeName);
            disk[root + 0x1B0] = (byte)name.Length;
            name.CopyTo(disk, root + 0x1B1);
            PutLong(disk, root + 0x1FC, 1);
            PutLong(disk, root + 20, BlockChecksum(disk, RootBlock, 20));

            // Bitmap block: one bit per block from block 2, set = free
            int bitmap = (RootBlock + 1) * BlockSize;
            for (int block = 2; block < Blocks; block++)
            {
                bool used = block < FirstDataBlock + dataBlocks || block == RootBlock || block == RootBlock + 1;
                if (!used)
                {
                    int bit = block - 2;
                    int offset = bitmap + 4 + (bit / 32) * 4;
                    PutLong(disk, offset, GetLong(disk, offset) | (1u << (bit % 32)));
                }
            }
            PutLong(disk, bitmap, BlockChecksum(disk, RootBlock + 1, 0));

            PutLong(disk, 4, BootChecksum(disk));
            return disk;
        }

        /// <summary>
        /// Boot disk viewer: an <c>.adf</c> to put in DF0:, whose boot block shows the image with a copper list
        /// (bitplane pointers, palette, line palettes) until the left mouse button, then goes on with the AmigaDOS boot.
        /// <para/>
        /// Lores PAL up to 320x256, 1x fetch. OCS/ECS images (up to 32 colors, EHB, HAM6, line palettes) boot with any
        /// Kickstart from 1.2; AGA images (64-256 colors, HAM8, 24 bit palette) need an AGA Amiga (A1200, A4000, CD32).
        /// </summary>
        /// <exception cref="ArgumentException">The image is wider than 320 pixels, taller than 256 lines, or has AGA line palettes.</exception>
        public static byte[] ToBootDisk(this AmigaPlanarImage image, string volumeName, DateTime? date = null)
        {
            var (diwStop, ddfStop, bplcon0, bplcon2, colors, aga) = image.LoresDisplay("Amiga boot disk");
            int bytesPerRow = image.BytesPerRow(16);
            int modulo = bytesPerRow - (image.Width + 15) / 16 * 2;

            var copper = new List<int>
            {
                0x008E, 0x2C81, 0x0090, diwStop, 0x0092, 0x0038, 0x0094, ddfStop,
                0x0100, bplcon0, 0x0102, 0, 0x0104, bplcon2, 0x0108, modulo, 0x010A, modulo,
            };
            foreach (var (register, value, _) in AmigaViewers.ResetMoves)
                copper.AddRange(new[] { register, value });
            int copperPlanes = copper.Count * 2;
            for (int p = 0; p < image.Depth; p++)
                copper.AddRange(new[] { 0xE0 + p * 4, 0, 0xE2 + p * 4, 0 });
            foreach (var (first, second, _) in image.CopperPalettes(colors, aga))
                copper.AddRange(new[] { first, second });
            copper.AddRange(new[] { 0xFFFF, 0xFFFE });

            // Data: the copper list, then the sequential bitplanes on a long boundary
            int planesOffset = (copper.Count * 2 + 3) & ~3;
            var planes = image.ToRawPlanes(false, 16);
            int dataSize = (planesOffset + planes.Length + BlockSize - 1) / BlockSize * BlockSize;
            var data = new byte[dataSize];
            for (int i = 0; i < copper.Count; i++)
                PutWord(data, i * 2, copper[i]);
            planes.CopyTo(data, planesOffset);

            var boot = BootCode.ToArray();
            PutLong(boot, ParamDataSize, (uint)dataSize);
            PutLong(boot, ParamPlanesOffset, (uint)planesOffset);
            PutLong(boot, ParamPlaneStep, (uint)(bytesPerRow * image.Height));
            PutWord(boot, ParamPlaneCount, image.Depth - 1);
            PutWord(boot, ParamCopperPlanes, copperPlanes);
            return Create(volumeName, boot, data, date);
        }
    }
}
