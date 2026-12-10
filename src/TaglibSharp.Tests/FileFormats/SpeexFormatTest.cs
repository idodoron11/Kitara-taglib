using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests.FileFormats
{
	[TestFixture]
	public class SpeexFormatTest : IFormatTest
	{
		// 3 s of a 32 kHz stereo tone from speexenc 1.2.1, tagged with mutagen.
		static readonly string sample_file = TestPath.Samples + "sample.spx";
		static readonly string tmp_file = TestPath.Samples + "tmpwrite.spx";
		File file;

		[OneTimeSetUp]
		public void Init ()
		{
			AdditionalFormats.Register ();
			file = File.Create (sample_file);
		}

		[Test]
		public void ResolvesAsOgg ()
		{
			Assert.IsInstanceOf<TagLib.Ogg.File> (file);
			Assert.AreEqual ("taglib/spx", file.MimeType);
		}

		[Test]
		public void ReadAudioProperties ()
		{
			Assert.AreEqual (32000, file.Properties.AudioSampleRate);
			Assert.AreEqual (2, file.Properties.AudioChannels);
			Assert.AreEqual (3, file.Properties.Duration.Seconds);
			StringAssert.StartsWith ("Speex", file.Properties.Description);
		}

		[Test]
		public void ReadTags ()
		{
			Assert.AreEqual ("Speex album", file.Tag.Album);
			Assert.AreEqual ("Speex artist", file.Tag.FirstPerformer);
			Assert.AreEqual ("Speex comment", file.Tag.Comment);
			Assert.AreEqual ("Acid Punk", file.Tag.FirstGenre);
			Assert.AreEqual ("Speex title", file.Tag.Title);
			Assert.AreEqual (6, file.Tag.Track);
			Assert.AreEqual (7, file.Tag.TrackCount);
			Assert.AreEqual (1234, file.Tag.Year);
		}

		[Test]
		public void ReadVendor ()
		{
			var comment = (TagLib.Ogg.XiphComment)file.GetTag (TagTypes.Xiph);
			Assert.AreEqual ("Encoded with Speex 1.2.1", comment.VendorId);
		}

		[Test]
		public void WriteStandardTags ()
		{
			StandardTests.WriteStandardTags (sample_file, tmp_file);
		}

		[Test]
		public void WriteExtendedTags ()
		{
			ExtendedTests.WriteExtendedTags (sample_file, tmp_file);
		}

		[Test]
		public void WriteKeepsAudioProperties ()
		{
			if (System.IO.File.Exists (tmp_file))
				System.IO.File.Delete (tmp_file);
			System.IO.File.Copy (sample_file, tmp_file);

			using (var tmp = File.Create (tmp_file)) {
				// A comment larger than one Ogg page.
				tmp.Tag.Lyrics = new string ('x', 70000);
				tmp.Save ();
			}

			using (var tmp = File.Create (tmp_file)) {
				Assert.AreEqual (70000, tmp.Tag.Lyrics.Length);
				Assert.AreEqual ("Speex title", tmp.Tag.Title);
				Assert.AreEqual (32000, tmp.Properties.AudioSampleRate);
				Assert.AreEqual (3, tmp.Properties.Duration.Seconds);
			}
		}

		[Test]
		public void TestCorruptionResistance ()
		{
			// The first 150 bytes: the header page and a cut comment page.
			StandardTests.TestCorruptionResistance (TestPath.Samples + "corrupt/a.spx");
		}
	}
}
