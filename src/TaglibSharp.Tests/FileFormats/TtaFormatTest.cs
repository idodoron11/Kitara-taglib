using NUnit.Framework;

namespace TaglibSharp.Tests.FileFormats
{
	/// <summary>
	///    TTA (True Audio) files: the APEv2 tag at the end of the file is read and written;
	///    a trailing ID3v1 tag and Lyrics3 v2 block are stepped over and ID3
	///    tags are not read.
	/// </summary>
	[TestFixture]
	public class TtaFormatTest
	{
		const string MimeType = "taglib/tta";

		// A TTA1 header: format 1, 2 channels, 16 bits, 44100 Hz, 132300 samples, CRC.
		static readonly byte[] Header = { (byte)'T', (byte)'T', (byte)'A', (byte)'1', 1, 0, 2, 0, 16, 0, 0x44, 0xAC, 0, 0, 0xCC, 0x04, 0x02, 0, 0, 0, 0, 0 };

		[Test]
		public void ReadsTheApeTag ()
		{
			EndTagFileTests.ReadsTheApeTag (MimeType, typeof (TagLib.Tta.File), Header);
		}

		[Test]
		public void SkipsATrailingId3v1Tag ()
		{
			EndTagFileTests.SkipsATrailingId3v1Tag (MimeType, Header);
		}

		[Test]
		public void SkipsATrailingId3v1TagAndLyrics3v2Block ()
		{
			EndTagFileTests.SkipsATrailingId3v1TagAndLyrics3v2Block (MimeType, Header);
		}

		[Test]
		public void IgnoresId3Tags ()
		{
			EndTagFileTests.IgnoresId3Tags (MimeType, Header);
		}

		[Test]
		public void WritesTheApeTagBeforeTheTrailingTags ()
		{
			EndTagFileTests.WritesTheApeTagBeforeTheTrailingTags (MimeType, Header);
		}

		[Test]
		public void WritesANewApeTag ()
		{
			EndTagFileTests.WritesANewApeTag (MimeType, Header);
		}

		[Test]
		public void IsRegisteredForItsExtension ()
		{
			Assert.AreEqual (typeof (TagLib.Tta.File), TagLib.FileTypes.AvailableTypes["taglib/tta"]);
		}

		[Test]
		public void MarksAnImpossibleApeFooterCorrupt ()
		{
			EndTagFileTests.MarksAnImpossibleApeFooterCorrupt (MimeType, Header);
		}
	}
}
