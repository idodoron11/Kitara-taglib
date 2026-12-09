using System;
using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests
{
	[TestFixture]
	public class FileTypesTest
	{
		[Test]
		public void DefaultTypesAreRegisteredForTheirMimeTypes ()
		{
			Assert.AreEqual (typeof (TagLib.Mpeg.AudioFile), FileTypes.AvailableTypes["taglib/mp3"]);
			Assert.AreEqual (typeof (TagLib.Flac.File), FileTypes.AvailableTypes["taglib/flac"]);
			Assert.AreEqual (typeof (TagLib.Riff.File), FileTypes.AvailableTypes["taglib/wav"]);
			Assert.AreEqual (typeof (TagLib.Jpeg.File), FileTypes.AvailableTypes["taglib/jpg"]);
		}

		[Test]
		public void EveryRegisteredTypeHasTheConstructorFileCreateCalls ()
		{
			var parameters = new[] { typeof (File.IFileAbstraction), typeof (ReadStyle) };
			foreach (var type in FileTypes.AvailableTypes.Values)
				Assert.IsNotNull (type.GetConstructor (parameters), type.FullName);
		}
	}
}
