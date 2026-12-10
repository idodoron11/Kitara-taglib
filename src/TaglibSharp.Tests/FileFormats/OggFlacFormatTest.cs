using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests.FileFormats
{
	[TestFixture]
	public class OggFlacFormatTest : IFormatTest
	{
		// 2 s of a 44.1 kHz stereo tone, FLAC in Ogg from FFmpeg, tagged with mutagen.
		static readonly string sample_file = TestPath.Samples + "sample_flac.oga";
		// The same stream with its VORBIS_COMMENT packet removed (header count 0).
		static readonly string no_comment_file = TestPath.Samples + "sample_flac_nocomment.oga";
		static readonly string tmp_file = TestPath.Samples + "tmpwrite_flac.oga";
		File file;

		[OneTimeSetUp]
		public void Init ()
		{
			AdditionalFormats.Register ();
			file = File.Create (sample_file);
		}

		[Test]
		public void ReadAudioProperties ()
		{
			Assert.IsInstanceOf<TagLib.Ogg.File> (file);
			Assert.AreEqual (44100, file.Properties.AudioSampleRate);
			Assert.AreEqual (2, file.Properties.AudioChannels);
			Assert.AreEqual (16, file.Properties.BitsPerSample);
			Assert.AreEqual (2, file.Properties.Duration.Seconds);
			Assert.AreEqual ("Ogg FLAC Audio", file.Properties.Description);
		}

		[Test]
		public void ReadTags ()
		{
			Assert.AreEqual ("Ogg FLAC album", file.Tag.Album);
			Assert.AreEqual ("Ogg FLAC artist", file.Tag.FirstPerformer);
			Assert.AreEqual ("Ogg FLAC comment", file.Tag.Comment);
			Assert.AreEqual ("Acid Punk", file.Tag.FirstGenre);
			Assert.AreEqual ("Ogg FLAC title", file.Tag.Title);
			Assert.AreEqual (6, file.Tag.Track);
			Assert.AreEqual (7, file.Tag.TrackCount);
			Assert.AreEqual (1234, file.Tag.Year);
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
		public void ReadWithoutComment ()
		{
			using (var nocomment = File.Create (no_comment_file)) {
				Assert.AreEqual (44100, nocomment.Properties.AudioSampleRate);
				Assert.AreEqual (2, nocomment.Properties.Duration.Seconds);
				Assert.IsTrue (nocomment.Tag.IsEmpty);
			}
		}

		[Test]
		public void WriteInsertsMissingComment ()
		{
			if (System.IO.File.Exists (tmp_file))
				System.IO.File.Delete (tmp_file);
			System.IO.File.Copy (no_comment_file, tmp_file);

			using (var tmp = File.Create (tmp_file)) {
				tmp.Tag.Title = "Inserted title";
				tmp.Save ();
			}

			using (var tmp = File.Create (tmp_file)) {
				Assert.AreEqual ("Inserted title", tmp.Tag.Title);
				Assert.AreEqual (2, tmp.Properties.Duration.Seconds);
			}

			// The comment is the first metadata block after STREAMINFO,
			// which is no longer flagged as the last block.
			var bytes = new ByteVector (System.IO.File.ReadAllBytes (tmp_file));
			int first = bytes.Find (new ByteVector (0x7F, (byte)'F', (byte)'L', (byte)'A', (byte)'C'));
			Assert.AreEqual (0x00, bytes[first + 13] & 0x80);
			int second = bytes.Find ("OggS", first);
			int segments = bytes[second + 26];
			Assert.AreEqual (0x84, bytes[second + 27 + segments]);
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
				Assert.AreEqual ("Ogg FLAC title", tmp.Tag.Title);
				Assert.AreEqual (44100, tmp.Properties.AudioSampleRate);
				Assert.AreEqual (2, tmp.Properties.Duration.Seconds);
			}
		}

		[Test]
		public void TestCorruptionResistance ()
		{
			// The first 100 bytes: the first packet cut short.
			StandardTests.TestCorruptionResistance (TestPath.Samples + "corrupt/a_flac.oga");
		}
	}
}
