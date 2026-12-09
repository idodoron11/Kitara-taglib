using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests
{
	[TestFixture]
	public class FileCreateTest
	{
		[Test]
		public void CreateRethrowsTheFileClassExceptionWithItsStackTrace ()
		{
			var data = new byte[1024];
			var abstraction = new MemoryFileAbstraction (data.Length, data);

			var e = Assert.Throws<CorruptFileException> (() => File.Create (abstraction, "taglib/flac", ReadStyle.Average));

			StringAssert.Contains ("TagLib.Flac.File", e.StackTrace);
		}
	}
}
