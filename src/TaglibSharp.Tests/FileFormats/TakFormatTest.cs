using NUnit.Framework;

namespace TaglibSharp.Tests.FileFormats
{
	/// <summary>
	///    TAK files: the APEv2 tag at the end of the file is read and written;
	///    a trailing ID3v1 tag and Lyrics3 v2 block are stepped over and ID3
	///    tags are not read.
	/// </summary>
	[TestFixture]
	public class TakFormatTest
	{
		const string MimeType = "taglib/tak";

		// The "tBaK" signature and the start of a stream-info metadata block.
		static readonly byte[] Header = { (byte)'t', (byte)'B', (byte)'a', (byte)'K', 0x01, 0x0B, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

		[Test]
		public void ReadsTheApeTag ()
		{
			EndTagFileTests.ReadsTheApeTag (MimeType, typeof (TagLib.Tak.File), Header);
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
			Assert.AreEqual (typeof (TagLib.Tak.File), TagLib.FileTypes.AvailableTypes["taglib/tak"]);
		}
	}
}
