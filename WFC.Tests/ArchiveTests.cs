using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests the formats of <see cref="WFCArchive"/>.</summary>
    [TestClass]
    public class ArchiveTests
    {
        public class Shape : IWFCSerializable
        {
            public string Name = "";
            public Shape? Next;
            public int LoadedSchema = -1;

            public virtual void Serialize(WFCArchive archive)
            {
                if (archive.IsLoading)
                    LoadedSchema = archive.ObjectSchema;
                archive.Serialize(ref Name);
                archive.SerializeObject(ref Next);
            }
        }

        public sealed class Box : Shape
        {
            public Rectangle Bounds;

            public override void Serialize(WFCArchive archive)
            {
                base.Serialize(archive);
                archive.Serialize(ref Bounds);
            }
        }

        public sealed class Unregistered : IWFCSerializable
        {
            public void Serialize(WFCArchive archive)
            {
            }
        }

        [ClassInitialize]
        public static void RegisterClasses(TestContext context)
        {
            WFCArchive.RegisterClass<Shape>("CShape", 1);
            WFCArchive.RegisterClass<Box>("CBox", 2, versionable: true);
        }

        private static byte[] Store(WFCArchiveFormat format, Action<WFCArchive> store, int codePage = 1252)
        {
            using MemoryStream stream = new();
            using (WFCArchive archive = new(stream, WFCArchiveMode.Storing, format, codePage))
                store(archive);
            return stream.ToArray();
        }

        private static void Load(WFCArchiveFormat format, byte[] bytes, Action<WFCArchive> load, int codePage = 1252)
        {
            using MemoryStream stream = new(bytes);
            using WFCArchive archive = new(stream, WFCArchiveMode.Loading, format, codePage);
            load(archive);
            Assert.AreEqual(stream.Length, stream.Position, "Everything was read.");
        }

        private static string Hex(byte[] bytes) => Convert.ToHexString(bytes);

        [TestMethod]
        [DataRow(WFCArchiveFormat.MfcUnicode, "FFFEFF02E5004100")]
        [DataRow(WFCArchiveFormat.MfcAnsi, "02E541")]
        [DataRow(WFCArchiveFormat.Wfc, "03C3A541")]
        public void StringsHaveTheirFormat(WFCArchiveFormat format, string expected)
        {
            string value = "åA";
            byte[] bytes = Store(format, archive => archive.Serialize(ref value));
            Assert.AreEqual(expected, Hex(bytes));
            string loaded = "";
            Load(format, bytes, archive => archive.Serialize(ref loaded));
            Assert.AreEqual(value, loaded);
        }

        [TestMethod]
        [DataRow(0, "00")]
        [DataRow(254, "FE")]
        [DataRow(255, "FFFF00")]
        [DataRow(0xFFFD, "FFFDFF")]
        [DataRow(0xFFFE, "FFFFFFFEFF0000")]
        [DataRow(70000, "FFFFFF70110100")]
        public void LongStringsHaveLongLengths(int length, string expected)
        {
            string value = new('x', length);
            foreach (WFCArchiveFormat format in new[] { WFCArchiveFormat.MfcAnsi, WFCArchiveFormat.MfcUnicode })
            {
                byte[] bytes = Store(format, archive => archive.Serialize(ref value));
                string prefix = format == WFCArchiveFormat.MfcUnicode ? "FFFEFF" + expected : expected;
                Assert.AreEqual(prefix, Hex(bytes)[..prefix.Length]);
                string loaded = "";
                // Each build of MFC can read the strings of the other.
                Load(WFCArchiveFormat.MfcAnsi, bytes, archive => archive.Serialize(ref loaded));
                Assert.AreEqual(value, loaded);
            }
        }

        [TestMethod]
        [DataRow(WFCArchiveFormat.MfcUnicode, 2, "0200")]
        [DataRow(WFCArchiveFormat.MfcAnsi, 0xFFFE, "FEFF")]
        [DataRow(WFCArchiveFormat.MfcAnsi, 0xFFFF, "FFFFFFFF0000")]
        [DataRow(WFCArchiveFormat.Wfc, 2, "02000000")]
        public void CountsHaveTheirFormat(WFCArchiveFormat format, int count, string expected)
        {
            byte[] bytes = Store(format, archive => archive.SerializeCount(ref count));
            Assert.AreEqual(expected, Hex(bytes));
            int loaded = 0;
            Load(format, bytes, archive => archive.SerializeCount(ref loaded));
            Assert.AreEqual(count, loaded);
        }

        [TestMethod]
        public void ValuesHaveTheLayoutOfWindows()
        {
            Rectangle rectangle = Rectangle.FromLTRB(1, 2, 4, 6);
            Point point = new(-1, 2);
            Size size = new(3, 4);
            ushort word = 0x1234;
            bool flag = true;
            float number = 1;
            byte[] bytes = Store(WFCArchiveFormat.MfcUnicode, Serialize);
            Assert.AreEqual("01000000020000000400000006000000" + "FFFFFFFF02000000" + "0300000004000000" + "3412" + "01000000"
                + "01" + "0000803F" + "0708", Hex(bytes));
            (rectangle, point, size, word, flag, number) = (default, default, default, 0, false, 0);
            Load(WFCArchiveFormat.MfcUnicode, bytes, Serialize);
            Assert.AreEqual(new Rectangle(1, 2, 3, 4), rectangle);
            Assert.AreEqual(new Point(-1, 2), point);
            Assert.AreEqual(new Size(3, 4), size);
            Assert.AreEqual(0x1234, word);
            Assert.IsTrue(flag);
            Assert.AreEqual(1f, number);

            void Serialize(WFCArchive archive)
            {
                archive.Serialize(ref rectangle);
                archive.Serialize(ref point);
                archive.Serialize(ref size);
                archive.Serialize(ref word);
                archive.SerializeBool32(ref flag);
                archive.Serialize(ref flag);
                archive.Serialize(ref number);
                Span<byte> raw = archive.IsStoring ? [7, 8] : stackalloc byte[2];
                archive.SerializeBytes(raw);
                Assert.AreEqual(8, raw[1]);
            }
        }

        // Written by an MFC application that was built with Visual C++ and stores the values of the test below.
        private const string UnicodeFile = "FFFEFF02E5004100FFFEFF0001000000020000000400000006000000FFFFFFFF020000000300000004000000010000000134"
            + "120000C03F000000000000044001020300FEFFFFFFFFFFFFFF02000A000000140000006E0000004600000005000000060000"
            + "0007000000080000000200FFFEFF017800FFFEFF0279007A000400FFFF01000600435368617065FFFEFF016100FFFF020004"
            + "0043426F78FFFEFF016200040001000000010000000200000002000000000004000380FFFEFF016300000000000000000000"
            + "000000000000000000";
        private const string AnsiFile = "02E5410001000000020000000400000006000000FFFFFFFF020000000300000004000000010000000134120000C03F000000"
            + "000000044001020300FEFFFFFFFFFFFFFF02000A000000140000006E00000046000000050000000600000007000000080000"
            + "000200017802797A0400FFFF010006004353686170650161FFFF0200040043426F7801620400010000000100000002000000"
            + "020000000000040003800163000000000000000000000000000000000000";

        [TestMethod]
        [DataRow(WFCArchiveFormat.MfcUnicode, UnicodeFile)]
        [DataRow(WFCArchiveFormat.MfcAnsi, AnsiFile)]
        public void FilesOfMfcStayTheSame(WFCArchiveFormat format, string file)
        {
            string text = "", empty = "x";
            Rectangle rectangle = default;
            Point point = default;
            Size size = default;
            bool windowsBool = false, flag = false;
            ushort word = 0;
            float single = 0;
            double number = 0;
            uint color = 0;
            long big = 0;
            List<Rectangle> rectangles = [];
            List<string> strings = [];
            List<Shape?> shapes = [];
            Load(format, Convert.FromHexString(file), Serialize);
            Assert.AreEqual("åA", text);
            Assert.AreEqual("", empty);
            Assert.AreEqual(Rectangle.FromLTRB(1, 2, 4, 6), rectangle);
            Assert.AreEqual(new Point(-1, 2), point);
            Assert.AreEqual(new Size(3, 4), size);
            Assert.IsTrue(windowsBool && flag);
            Assert.AreEqual(0x1234, word);
            Assert.AreEqual(1.5f, single);
            Assert.AreEqual(2.5, number);
            Assert.AreEqual(Color.FromArgb(1, 2, 3), ColorTranslator.FromWin32((int)color));
            Assert.AreEqual(-2, big);
            CollectionAssert.AreEqual(new[] { new Rectangle(10, 20, 100, 50), Rectangle.FromLTRB(5, 6, 7, 8) }, rectangles);
            CollectionAssert.AreEqual(new[] { "x", "yz" }, strings);
            CollectionAssert.AreEqual(new[] { "a", null, "b", "c" }, shapes.Select(shape => shape?.Name).ToArray());
            Assert.AreSame(shapes[2], shapes[0]!.Next);
            Assert.AreSame(shapes[2], shapes[2]!.Next);
            Assert.AreEqual(new Rectangle(1, 1, 1, 1), ((Box)shapes[2]!).Bounds);
            Assert.AreEqual(file, Hex(Store(format, Serialize)));

            void Serialize(WFCArchive archive)
            {
                archive.Serialize(ref text);
                archive.Serialize(ref empty);
                archive.Serialize(ref rectangle);
                archive.Serialize(ref point);
                archive.Serialize(ref size);
                archive.SerializeBool32(ref windowsBool);
                archive.Serialize(ref flag);
                archive.Serialize(ref word);
                archive.Serialize(ref single);
                archive.Serialize(ref number);
                archive.Serialize(ref color);
                archive.Serialize(ref big);
                archive.SerializeList(rectangles, (WFCArchive ar, ref Rectangle item) => ar.Serialize(ref item));
                archive.SerializeList(strings, (WFCArchive ar, ref string item) => ar.Serialize(ref item));
                archive.SerializeList(shapes, (WFCArchive ar, ref Shape? item) => ar.SerializeObject(ref item));
            }
        }

        [TestMethod]
        public void ObjectsAreStoredOnce()
        {
            Box box = new() { Name = "b", Bounds = new Rectangle(1, 1, 1, 1) };
            box.Next = box;
            List<Shape?> shapes = [new Shape { Name = "a", Next = box }, null, box, new Box { Name = "c" }];
            byte[] bytes = Store(WFCArchiveFormat.MfcAnsi, Serialize);
            // Class 1, object 2 (a), class 3, and object 4 (b), which refers to itself; null; object 4; object 5 (c) of class 3.
            string name = Hex(Encoding.ASCII.GetBytes("CShape"));
            string boxName = Hex(Encoding.ASCII.GetBytes("CBox"));
            Assert.AreEqual("0400" + $"FFFF01000600{name}" + "0161" + $"FFFF02000400{boxName}" + "0162" + "0400"
                + "01000000010000000200000002000000" + "0000" + "0400" + "0380" + "0163" + "0000" + new string('0', 32), Hex(bytes));

            List<Shape?> stored = shapes;
            shapes = [new Shape()];
            Load(WFCArchiveFormat.MfcAnsi, bytes, Serialize);
            CollectionAssert.AreEqual(stored.Select(shape => shape?.Name).ToArray(), shapes.Select(shape => shape?.Name).ToArray());
            Assert.AreSame(shapes[2], shapes[0]!.Next);
            Assert.AreSame(shapes[2], shapes[2]!.Next);
            Assert.AreEqual(box.Bounds, ((Box)shapes[2]!).Bounds);
            Assert.AreEqual(1, shapes[0]!.LoadedSchema);
            Assert.AreEqual(2, shapes[2]!.LoadedSchema);

            void Serialize(WFCArchive archive) =>
                archive.SerializeList(shapes, (WFCArchive ar, ref Shape? shape) => ar.SerializeObject(ref shape));
        }

        [TestMethod]
        public void ManyObjectsHaveLongTags()
        {
            List<Shape?> shapes = Enumerable.Range(0, 0x8001).Select(i => (Shape?)new Shape { Name = $"{i}" }).ToList();
            shapes.Add(shapes[^1]);
            byte[] bytes = Store(WFCArchiveFormat.MfcUnicode, Serialize);
            // Class 1 is known, and the last object has the number 0x8002.
            Assert.AreEqual("FF7F02800000", Hex(bytes)[^12..]);
            shapes = [];
            Load(WFCArchiveFormat.MfcUnicode, bytes, Serialize);
            Assert.AreEqual(0x8002, shapes.Count);
            Assert.AreSame(shapes[^1], shapes[^2]);

            void Serialize(WFCArchive archive) =>
                archive.SerializeList(shapes, (WFCArchive ar, ref Shape? shape) => ar.SerializeObject(ref shape));
        }

        [TestMethod]
        [DataRow("FFFF010004004358585858", DisplayName = "Unknown class")]
        [DataRow("FFFF02000600435368617065", DisplayName = "Unknown schema")]
        [DataRow("0500", DisplayName = "Unknown object")]
        [DataRow("0080", DisplayName = "Null as a class")]
        public void DamagedObjectsAreRejected(string bytes)
        {
            Shape? shape = null;
            Assert.ThrowsExactly<InvalidDataException>(() =>
                Load(WFCArchiveFormat.MfcUnicode, Convert.FromHexString(bytes), archive => archive.SerializeObject(ref shape)));
        }

        [TestMethod]
        public void DamagedLengthsAreRejected()
        {
            string value = "";
            Assert.ThrowsExactly<EndOfStreamException>(() => Load(WFCArchiveFormat.MfcAnsi,
                Convert.FromHexString("FFFFFFFFFFFF7F61"), archive => archive.Serialize(ref value)));
            Unregistered? unregistered = new();
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                Store(WFCArchiveFormat.Wfc, archive => archive.SerializeObject(ref unregistered)));
        }

        [TestMethod]
        public void BaseStreamContinuesTheArchive()
        {
            int number = 5;
            byte[] bytes = Store(WFCArchiveFormat.Wfc, archive =>
            {
                archive.Serialize(ref number);
                archive.BaseStream.WriteByte(9);
                archive.Serialize(ref number);
            });
            Assert.AreEqual("050000000905000000", Hex(bytes));
        }

        private sealed class NoteDocument : WFCDocument
        {
            public string Note = "";
            public bool Fail;

            public override void Serialize(WFCArchive archive)
            {
                archive.Serialize(ref Note);
                if (Fail)
                    throw new InvalidDataException();
            }
        }

        private sealed class NoteView : WFCView;

        [TestMethod]
        public void TemplateChoosesTheFormat()
        {
            string directory = Directory.CreateTempSubdirectory("wfc").FullName;
            try
            {
                WFCMultiDocTemplate<NoteDocument, NoteView> template = new()
                {
                    Icon = SystemIcons.Application,
                    Title = "Note",
                    Description = "Note",
                    ArchiveFormat = WFCArchiveFormat.MfcAnsi,
                    AnsiCodePage = 1251,
                    DocumentFactory = () => new NoteDocument { Title = "" }
                };
                string path = Path.Combine(directory, "a.wfctestnote");
                NoteDocument document = (NoteDocument)template.CreateDocument();
                document.Note = "Ж";
                template.SaveDocument(document, path);
                Assert.AreEqual("01C6", Hex(File.ReadAllBytes(path)));
                Assert.AreEqual("a.wfctestnote", document.Title);
                document = (NoteDocument)template.OpenDocument(path);
                Assert.AreEqual("Ж", document.Note);
                Assert.AreEqual("a.wfctestnote", document.Title);

                document.Fail = true;
                document.Note = "lost";
                Assert.ThrowsExactly<InvalidDataException>(() => template.SaveDocument(document, path));
                Assert.AreEqual("01C6", Hex(File.ReadAllBytes(path)), "The file is intact.");
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
