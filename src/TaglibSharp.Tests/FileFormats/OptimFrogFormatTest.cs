using NUnit.Framework;

namespace TaglibSharp.Tests.FileFormats
{
	/// <summary>
	///    OptimFROG files: the APEv2 tag at the end of the file is read and written;
	///    a trailing ID3v1 tag and Lyrics3 v2 block are stepped over and ID3
	///    tags are not read.
	/// </summary>
	[TestFixture]
	public class OptimFrogFormatTest
	{
		const string MimeType = "taglib/ofr";

		// An OptimFROG-like header: "OFR ", header size 15, then sample count, format and version bytes.
		static readonly byte[] Header = { (byte)'O', (byte)'F', (byte)'R', (byte)' ', 15, 0, 0, 0, 0xCC, 0x04, 0x02, 0, 0, 0, 1, 1, 0, 0x44, 0xAC, 0, 0, 0, 0 };

		[Test]
		public void ReadsTheApeTag ()
		{
			EndTagFileTests.ReadsTheApeTag (MimeType, typeof (TagLib.OptimFrog.File), Header);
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
			Assert.AreEqual (typeof (TagLib.OptimFrog.File), TagLib.FileTypes.AvailableTypes["taglib/ofr"]);
			Assert.AreEqual (typeof (TagLib.OptimFrog.File), TagLib.FileTypes.AvailableTypes["taglib/ofs"]);
		}

		[Test]
		public void ReadsTheApeTagOfADualStreamFile ()
		{
			EndTagFileTests.ReadsTheApeTag ("taglib/ofs", typeof (TagLib.OptimFrog.File), Header);
		}
	}
}
