using System;
using System.Text;
using NUnit.Framework;
using TagLib;

namespace TaglibSharp.Tests.FileFormats
{
	/// <summary>
	///    Shared checks for the file types that read only an APEv2 tag at
	///    the end of the file (<see cref="TagLib.Ape.EndTagFile" />), run
	///    on files built in memory: a format header, filler audio data and
	///    the tags under test.
	/// </summary>
	public static class EndTagFileTests
	{
		const int AudioSize = 4096;

		// The end-tag types are registered by AdditionalFormats, not built into FileTypes.
		static EndTagFileTests ()
		{
			AdditionalFormats.Register ();
		}

		/// <summary>
		///    Builds a file: an optional ID3v2 tag, the header, filler
		///    audio, then the optional APEv2 tag, Lyrics3 v2 block and
		///    ID3v1 tag.
		/// </summary>
		public static byte[] Build (byte[] header, string apeTitle = null, string id3v2Title = null,
			string id3v1Title = null, bool lyrics3 = false)
		{
			var data = new ByteVector ();
			if (id3v2Title != null)
				data.Add (new TagLib.Id3v2.Tag { Title = id3v2Title }.Render ());
			data.Add (header);
			var audio = new byte[AudioSize];
			for (int i = 0; i < audio.Length; i++)
				audio[i] = (byte)(i * 7 + 3);
			data.Add (audio);
			if (apeTitle != null)
				data.Add (new TagLib.Ape.Tag { Title = apeTitle, Album = "APE album" }.Render ());
			if (lyrics3)
				data.Add (Lyrics3v2Block ("Some lyrics"));
			if (id3v1Title != null)
				data.Add (new TagLib.Id3v1.Tag { Title = id3v1Title }.Render ());
			return data.Data;
		}

		/// <summary>
		///    A Lyrics3 v2 block holding one LYR field.
		/// </summary>
		public static byte[] Lyrics3v2Block (string lyrics)
		{
			var body = "LYRICSBEGIN" + "LYR" + lyrics.Length.ToString ("D5") + lyrics;
			return Encoding.ASCII.GetBytes (body + body.Length.ToString ("D6") + "LYRICS200");
		}

		public static File Open (string mimetype, byte[] data)
		{
			return File.Create (new MemoryFileAbstraction (data.Length + 4096, data), mimetype, ReadStyle.Average);
		}

		public static void ReadsTheApeTag (string mimetype, Type expected, byte[] header)
		{
			var file = Open (mimetype, Build (header, apeTitle: "APE title"));

			Assert.AreEqual (expected, file.GetType ());
			Assert.AreEqual (TagTypes.Ape, file.TagTypesOnDisk);
			Assert.AreEqual ("APE title", file.Tag.Title);
			Assert.AreEqual ("APE album", file.Tag.Album);
			Assert.IsFalse (file.PossiblyCorrupt);
		}

		public static void SkipsATrailingId3v1TagAndLyrics3v2Block (string mimetype, byte[] header)
		{
			var file = Open (mimetype, Build (header, apeTitle: "APE title", id3v1Title: "ID3v1 title", lyrics3: true));

			Assert.AreEqual (TagTypes.Ape, file.TagTypesOnDisk);
			Assert.AreEqual ("APE title", file.Tag.Title);
			Assert.IsNull (file.GetTag (TagTypes.Id3v1, false));
		}

		public static void SkipsATrailingId3v1Tag (string mimetype, byte[] header)
		{
			var file = Open (mimetype, Build (header, apeTitle: "APE title", id3v1Title: "ID3v1 title"));

			Assert.AreEqual ("APE title", file.Tag.Title);
		}

		public static void IgnoresId3Tags (string mimetype, byte[] header)
		{
			var file = Open (mimetype, Build (header, id3v2Title: "ID3v2 title", id3v1Title: "ID3v1 title"));

			Assert.AreEqual (TagTypes.None, file.TagTypesOnDisk);
			Assert.IsNull (file.GetTag (TagTypes.Id3v2, false));
			Assert.IsNull (file.GetTag (TagTypes.Id3v1, false));
			Assert.IsNull (file.GetTag (TagTypes.Ape, false));
			Assert.IsNull (file.Tag.Title);
		}

		public static void WritesTheApeTagBeforeTheTrailingTags (string mimetype, byte[] header)
		{
			var data = Build (header, apeTitle: "Old title", id3v1Title: "ID3v1 title", lyrics3: true);
			var abstraction = new MemoryFileAbstraction (data.Length + 4096, data);

			var file = File.Create (abstraction, mimetype, ReadStyle.Average);
			file.Tag.Title = "A much longer new title than before";
			file.Save ();

			var bytes = ((System.IO.MemoryStream)abstraction.ReadStream).ToArray ();
			var reread = File.Create (new MemoryFileAbstraction (bytes.Length, bytes), mimetype, ReadStyle.Average);
			Assert.AreEqual ("A much longer new title than before", reread.Tag.Title);
			Assert.AreEqual ("APE album", reread.Tag.Album);
			var tail = new ByteVector (bytes).Mid (bytes.Length - 128);
			Assert.IsTrue (tail.StartsWith ("TAG"), "the ID3v1 tag stays last");
			Assert.AreEqual (header, new ByteVector (bytes).Mid (0, header.Length).Data, "the audio is untouched");
		}

		public static void WritesANewApeTag (string mimetype, byte[] header)
		{
			var data = Build (header);
			var abstraction = new MemoryFileAbstraction (data.Length + 4096, data);

			var file = File.Create (abstraction, mimetype, ReadStyle.Average);
			file.Tag.Title = "New title";
			file.Save ();

			var bytes = ((System.IO.MemoryStream)abstraction.ReadStream).ToArray ();
			Assert.AreEqual (data, new ByteVector (bytes).Mid (0, data.Length).Data, "the tag is appended");
			var reread = File.Create (new MemoryFileAbstraction (bytes.Length, bytes), mimetype, ReadStyle.Average);
			Assert.AreEqual ("New title", reread.Tag.Title);
		}

		public static void MarksAnImpossibleApeFooterCorrupt (string mimetype, byte[] header)
		{
			var data = new ByteVector (Build (header));
			var footer = new TagLib.Ape.Tag { Title = "x" }.Render ();
			footer = footer.Mid (footer.Count - 32);
			// A tag size larger than the whole file.
			footer = footer.Mid (0, 12) + ByteVector.FromUInt (0x7FFFFFF0, false) + footer.Mid (16);
			data.Add (footer);

			var file = Open (mimetype, data.Data);

			Assert.IsTrue (file.PossiblyCorrupt);
			Assert.IsNull (file.GetTag (TagTypes.Ape, false));
		}
	}
}
