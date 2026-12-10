using System;
using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests.FileFormats
{
	// ".dsd" files hold either DSF or DSDIFF content and are opened by content.
	// sample_dsf.dsd: a script-written DSF (one 4096-byte block per channel) with
	// an ID3v2.3 tag rendered by mutagen; sample_dff.dsd: a copy of sample.dff.
	[TestFixture]
	public class DsdFormatTest
	{
		[OneTimeSetUp]
		public void Init ()
		{
			AdditionalFormats.Register ();
		}

		[Test]
		public void ReadsDsfContent ()
		{
			using (var file = File.Create (TestPath.Samples + "sample_dsf.dsd")) {
				Assert.IsInstanceOf<TagLib.Dsf.File> (file);
				Assert.AreEqual ("taglib/dsd", file.MimeType);
				Assert.AreEqual (2822400, file.Properties.AudioSampleRate);
				Assert.AreEqual ("Dsf title", file.Tag.Title);
				Assert.AreEqual ("Dsf artist", file.Tag.FirstPerformer);
			}
		}

		[Test]
		public void ReadsDsdiffContent ()
		{
			using (var file = File.Create (TestPath.Samples + "sample_dff.dsd")) {
				Assert.IsInstanceOf<TagLib.Dsdiff.File> (file);
				Assert.AreEqual ("taglib/dsd", file.MimeType);
				Assert.AreEqual (2822400, file.Properties.AudioSampleRate);
				Assert.AreEqual ("Dsdiff title", file.Tag.Title);
				Assert.AreEqual ("Dsdiff artist", file.Tag.FirstPerformer);
			}
		}

		[Test]
		public void RejectsOtherContent ()
		{
			var data = new byte[64];
			var abstraction = new NamedMemoryFileAbstraction ("x.dsd", data);
			Assert.Throws<UnsupportedFormatException> (() => File.Create (abstraction));
		}

		class NamedMemoryFileAbstraction : File.IFileAbstraction
		{
			readonly byte[] data;

			public NamedMemoryFileAbstraction (string name, byte[] data)
			{
				Name = name;
				this.data = data;
			}

			public string Name { get; }

			public System.IO.Stream ReadStream => new System.IO.MemoryStream (data, false);

			public System.IO.Stream WriteStream => throw new NotSupportedException ();

			public void CloseStream (System.IO.Stream stream)
			{
				stream.Dispose ();
			}
		}
	}
}
