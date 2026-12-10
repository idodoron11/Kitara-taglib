using System;
using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests.FileFormats
{
	// The DSDIFF samples are written by a script: FRM8 with FVER, PROP (FS, CHNL,
	// CMPR) and 10 ms of 2.8224 MHz stereo DSD; ID3v2.3 tags rendered by mutagen.
	[TestFixture]
	public class DsdiffFormatTest : IFormatTest
	{
		// A root "ID3 " chunk and a DIIN chunk.
		static readonly string sample_file = TestPath.Samples + "sample.dff";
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
			Assert.IsInstanceOf<TagLib.Dsdiff.File> (file);
			Assert.AreEqual (2822400, file.Properties.AudioSampleRate);
			Assert.AreEqual (2, file.Properties.AudioChannels);
			Assert.AreEqual (1, file.Properties.BitsPerSample);
			Assert.AreEqual (TimeSpan.FromMilliseconds (10), file.Properties.Duration);
			Assert.AreEqual ("DSDIFF DSD Audio", file.Properties.Description);
		}

		[Test]
		public void ReadTags ()
		{
			Assert.AreEqual (TagTypes.Id3v2, file.TagTypesOnDisk);
			Assert.AreEqual ("Dsdiff album", file.Tag.Album);
			Assert.AreEqual ("Dsdiff artist", file.Tag.FirstPerformer);
			Assert.AreEqual ("Dsdiff comment", file.Tag.Comment);
			Assert.AreEqual ("Rock", file.Tag.FirstGenre);
			Assert.AreEqual ("Dsdiff title", file.Tag.Title);
			Assert.AreEqual (1, file.Tag.Track);
			Assert.AreEqual (2016, file.Tag.Year);
		}

		[Test]
		public void ReadDiinBesideId3 ()
		{
			var diin = ((TagLib.Dsdiff.File)file).DiinTag;
			Assert.AreEqual ("DIIN title", diin.Title);
			Assert.AreEqual ("DIIN artist", diin.Artist);
		}

		[Test]
		public void ReadId3InProp ()
		{
			using (var prop = File.Create (TestPath.Samples + "sample_prop_id3.dff")) {
				Assert.AreEqual (TagTypes.Id3v2, prop.TagTypesOnDisk);
				Assert.AreEqual ("Dsdiff PROP title", prop.Tag.Title);
				Assert.AreEqual ("Dsdiff PROP artist", prop.Tag.FirstPerformer);
				Assert.AreEqual (TimeSpan.FromMilliseconds (10), prop.Properties.Duration);
			}
		}

		[Test]
		public void ReadDiinWithoutId3 ()
		{
			using (var diin = File.Create (TestPath.Samples + "sample_diin.dff")) {
				Assert.AreEqual (TagTypes.None, diin.TagTypesOnDisk);
				Assert.IsNull (diin.GetTag (TagTypes.Id3v2));
				Assert.AreEqual ("DIIN title", diin.Tag.Title);
				Assert.AreEqual ("DIIN artist", diin.Tag.FirstPerformer);
				Assert.IsNull (diin.Tag.Album);
			}
		}

		[Test]
		public void ReadDstProperties ()
		{
			using (var dst = File.Create (TestPath.Samples + "sample_dst.dff")) {
				Assert.AreEqual (2822400, dst.Properties.AudioSampleRate);
				Assert.AreEqual (TimeSpan.FromSeconds (1), dst.Properties.Duration);
				Assert.AreEqual ("DSDIFF DST Audio", dst.Properties.Description);
				Assert.IsNull (dst.Tag.Title);
				Assert.IsNull (((TagLib.Dsdiff.File)dst).DiinTag);
			}
		}

		[Test]
		public void SaveIsNotSupported ()
		{
			Assert.Throws<NotSupportedException> (() => file.Save ());
		}

		[Test]
		public void ChunkPastEndMarksCorrupt ()
		{
			// Cut inside the DSD sound data chunk.
			var bytes = System.IO.File.ReadAllBytes (sample_file);
			var cut = new byte[200];
			Array.Copy (bytes, cut, cut.Length);
			using (var damaged = File.Create (new MemoryFileAbstraction (cut.Length, cut), "taglib/dff", ReadStyle.Average)) {
				Assert.IsTrue (damaged.PossiblyCorrupt);
				Assert.AreEqual (2822400, damaged.Properties.AudioSampleRate);
			}
		}

		[Test]
		public void TestCorruptionResistance ()
		{
			// The first 40 bytes: FRM8 and FVER, PROP cut short.
			StandardTests.TestCorruptionResistance (TestPath.Samples + "corrupt/a.dff");
		}
	}
}
