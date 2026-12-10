using NUnit.Framework;

namespace TaglibSharp.Tests.FileFormats
{
	/// <summary>
	///    AC3 (Dolby Digital) files: the APEv2 tag at the end of the file is read and written;
	///    a trailing ID3v1 tag and Lyrics3 v2 block are stepped over and ID3
	///    tags are not read.
	/// </summary>
	[TestFixture]
	public class Ac3FormatTest
	{
		const string MimeType = "taglib/ac3";

		// An AC3 sync frame start: sync word 0x0B77, CRC, 48 kHz / 192 kbit/s, bsid 8.
		static readonly byte[] Header = { 0x0B, 0x77, 0x12, 0x34, 0x14, 0x40, 0x43, 0xFF };

		[Test]
		public void ReadsTheApeTag ()
		{
			EndTagFileTests.ReadsTheApeTag (MimeType, typeof (TagLib.Ac3.File), Header);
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
			Assert.AreEqual (typeof (TagLib.Ac3.File), TagLib.FileTypes.AvailableTypes["taglib/ac3"]);
		}
	}
}
