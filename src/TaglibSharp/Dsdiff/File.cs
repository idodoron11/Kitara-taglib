//
// File.cs: Provides tagging and properties support for DSDIFF files.
//
// Copyright (C) 2026 Kitara contributors
//
// This library is free software; you can redistribute it and/or modify
// it  under the terms of the GNU Lesser General Public License version
// 2.1 as published by the Free Software Foundation.
//
// This library is distributed in the hope that it will be useful, but
// WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
// Lesser General Public License for more details.
//
// You should have received a copy of the GNU Lesser General Public
// License along with this library; if not, write to the Free Software
// Foundation, Inc., 59 Temple Place, Suite 330, Boston, MA  02111-1307
// USA
//

using System;

namespace TagLib.Dsdiff
{
	/// <summary>
	///    This class extends <see cref="TagLib.File" /> to provide
	///    support for reading tags and properties from DSDIFF (Philips
	///    "DSD Interchange File Format", ".dff") files.
	/// </summary>
	/// <remarks>
	///    <para>A DSDIFF file is a "FRM8" chunk of form type "DSD "
	///    holding chunks with 4-byte ids and 64-bit big-endian sizes,
	///    each padded to an even length. The properties come from the
	///    "PROP" chunk ("FS  ", "CHNL", "CMPR") and the "DSD " or "DST "
	///    sound data chunk.</para>
	///    <para>Tags: an ID3v2 tag in an "ID3 " chunk at the root (where
	///    most taggers write it) or inside "PROP" (where FFmpeg reads
	///    it), the root one first. The "DIIN" chunk's "DITI" (title) and
	///    "DIAR" (artist) are available as <see cref="DiinTag" />;
	///    <see cref="Tag" /> uses them only when the file has no ID3v2
	///    tag.</para>
	///    <para>Saving is not supported.</para>
	///    <para>This type is not built into <see cref="FileTypes" />;
	///    register it with <see cref="FileTypes.Register" /> or call
	///    <see cref="AdditionalFormats.Register" />.</para>
	/// </remarks>
	[SupportedMimeType ("taglib/dff", "dff")]
	[SupportedMimeType ("audio/x-dff")]
	[SupportedMimeType ("audio/dff")]
	public class File : TagLib.File
	{
		#region Private Fields

		Id3v2.Tag id3v2_tag;

		DiinTag diin_tag;

		readonly CombinedTag tag = new CombinedTag ();

		Properties properties;

		/// <summary>
		///    The longest "DITI" or "DIAR" text read, in bytes.
		/// </summary>
		const int max_text_length = 0x10000;

		#endregion



		#region Public Static Fields

		/// <summary>
		///    The identifier of the outer chunk, "FRM8".
		/// </summary>
		public static readonly ReadOnlyByteVector FileIdentifier = "FRM8";

		/// <summary>
		///    The form type of a DSDIFF file, "DSD ".
		/// </summary>
		public static readonly ReadOnlyByteVector FormType = "DSD ";

		#endregion



		#region Constructors

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="File" /> for a specified path in the local file
		///    system and specified read style.
		/// </summary>
		/// <param name="path">
		///    A <see cref="string" /> object containing the path of the
		///    file to use in the new instance.
		/// </param>
		/// <param name="propertiesStyle">
		///    A <see cref="ReadStyle" /> value specifying at what level
		///    of accuracy to read the media properties, or <see
		///    cref="ReadStyle.None" /> to ignore the properties.
		/// </param>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="path" /> is <see langword="null" />.
		/// </exception>
		public File (string path, ReadStyle propertiesStyle)
			: this (new LocalFileAbstraction (path), propertiesStyle)
		{
		}

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="File" /> for a specified path in the local file
		///    system with an average read style.
		/// </summary>
		/// <param name="path">
		///    A <see cref="string" /> object containing the path of the
		///    file to use in the new instance.
		/// </param>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="path" /> is <see langword="null" />.
		/// </exception>
		public File (string path) : this (path, ReadStyle.Average)
		{
		}

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="File" /> for a specified file abstraction and
		///    specified read style.
		/// </summary>
		/// <param name="abstraction">
		///    A <see cref="TagLib.File.IFileAbstraction" /> object to use when
		///    reading from and writing to the file.
		/// </param>
		/// <param name="propertiesStyle">
		///    A <see cref="ReadStyle" /> value specifying at what level
		///    of accuracy to read the media properties, or <see
		///    cref="ReadStyle.None" /> to ignore the properties.
		/// </param>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="abstraction" /> is <see langword="null"
		///    />.
		/// </exception>
		/// <exception cref="CorruptFileException">
		///    The file is not a DSDIFF file.
		/// </exception>
		public File (IFileAbstraction abstraction, ReadStyle propertiesStyle)
			: base (abstraction)
		{
			Mode = AccessMode.Read;
			try {
				Read (propertiesStyle);
			} finally {
				Mode = AccessMode.Closed;
			}

			UpdateTag ();
			TagTypesOnDisk = TagTypes;
		}

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="File" /> for a specified file abstraction with an
		///    average read style.
		/// </summary>
		/// <param name="abstraction">
		///    A <see cref="TagLib.File.IFileAbstraction" /> object to use when
		///    reading from and writing to the file.
		/// </param>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="abstraction" /> is <see langword="null"
		///    />.
		/// </exception>
		public File (IFileAbstraction abstraction)
			: this (abstraction, ReadStyle.Average)
		{
		}

		#endregion



		#region Public Properties

		/// <summary>
		///    Gets a abstract representation of all tags stored in the
		///    current instance.
		/// </summary>
		/// <value>
		///    The ID3v2 tag when the file has one, else the DIIN tag
		///    when it has one, else an empty tag.
		/// </value>
		public override Tag Tag {
			get { return tag; }
		}

		/// <summary>
		///    Gets the title and artist of the file's "DIIN" chunk.
		/// </summary>
		/// <value>
		///    A <see cref="Dsdiff.DiinTag" /> object, or <see
		///    langword="null" /> when the file has no "DIIN" chunk with
		///    a title or an artist.
		/// </value>
		public DiinTag DiinTag {
			get { return diin_tag; }
		}

		/// <summary>
		///    Gets the media properties of the file represented by the
		///    current instance.
		/// </summary>
		/// <value>
		///    A <see cref="TagLib.Properties" /> object containing the
		///    media properties of the file represented by the current
		///    instance, or <see langword="null" /> when they were not
		///    read.
		/// </value>
		public override Properties Properties {
			get { return properties; }
		}

		#endregion



		#region Public Methods

		/// <summary>
		///    Saving DSDIFF files is not supported.
		/// </summary>
		/// <exception cref="NotSupportedException">
		///    Always.
		/// </exception>
		public override void Save ()
		{
			throw new NotSupportedException ("Saving DSDIFF files is not supported.");
		}

		/// <summary>
		///    Removes a set of tag types from the current instance.
		/// </summary>
		/// <param name="types">
		///    A bitwise combined <see cref="TagLib.TagTypes" /> value
		///    containing tag types to be removed from the file.
		/// </param>
		/// <remarks>
		///    In order to remove all tags from a file, pass <see
		///    cref="TagTypes.AllTags" /> as <paramref name="types" />;
		///    that also removes the DIIN tag.
		/// </remarks>
		public override void RemoveTags (TagTypes types)
		{
			if ((types & TagTypes.Id3v2) != 0)
				id3v2_tag = null;

			if (types == TagTypes.AllTags)
				diin_tag = null;

			UpdateTag ();
		}

		/// <summary>
		///    Gets a tag of a specified type from the current instance,
		///    optionally creating a new tag if possible.
		/// </summary>
		/// <param name="type">
		///    A <see cref="TagLib.TagTypes" /> value indicating the
		///    type of tag to read.
		/// </param>
		/// <param name="create">
		///    A <see cref="bool" /> value specifying whether or not to
		///    try and create the tag if one is not found.
		/// </param>
		/// <returns>
		///    The ID3v2 tag for <see cref="TagTypes.Id3v2" />; <see
		///    langword="null" /> for every other type.
		/// </returns>
		public override Tag GetTag (TagTypes type, bool create)
		{
			if (type != TagTypes.Id3v2)
				return null;

			if (id3v2_tag == null && create) {
				id3v2_tag = new Id3v2.Tag ();
				UpdateTag ();
			}

			return id3v2_tag;
		}

		#endregion



		#region Private Methods

		void UpdateTag ()
		{
			if (id3v2_tag != null)
				tag.SetTags (id3v2_tag);
			else if (diin_tag != null)
				tag.SetTags (diin_tag);
			else
				tag.SetTags ();
		}

		void Read (ReadStyle style)
		{
			Seek (0);
			ByteVector header = ReadBlock (16);
			if (header.Count < 16 || !header.StartsWith (FileIdentifier) || !header.ContainsAt (FormType, 12))
				throw new CorruptFileException ("File does not begin with a DSDIFF header.");

			long form_end = Math.Min (12 + (long)header.Mid (4, 8).ToULong (), Length);

			long root_id3 = -1;
			long prop_id3 = -1;
			var stream = new StreamInfo ();

			foreach (var chunk in Chunks (16, form_end)) {
				switch (chunk.Id) {
				case "PROP":
					ReadProp (chunk, stream, ref prop_id3);
					break;
				case "DSD ":
					stream.Compression = "DSD ";
					stream.DataSize = chunk.Size;
					break;
				case "DST ":
					stream.Compression = "DST ";
					stream.DataSize = chunk.Size;
					foreach (var sub in Chunks (chunk.DataStart, chunk.DataEnd)) {
						if (sub.Id == "FRTE" && sub.Size >= 6) {
							Seek (sub.DataStart);
							ByteVector frte = ReadBlock (6);
							stream.DstFrames = frte.Mid (0, 4).ToUInt ();
							stream.DstFrameRate = frte.Mid (4, 2).ToUShort ();
							break;
						}
					}
					break;
				case "DIIN":
					ReadDiin (chunk);
					break;
				case "ID3 ":
					if (root_id3 < 0)
						root_id3 = chunk.DataStart;
					break;
				}
			}

			long id3 = root_id3 >= 0 ? root_id3 : prop_id3;
			if (id3 >= 0) {
				Seek (id3);
				if (ReadBlock (3) == "ID3")
					id3v2_tag = new Id3v2.Tag (this, id3, style);
			}

			if (style != ReadStyle.None && stream.SampleRate > 0 && stream.Channels > 0)
				properties = new Properties (stream.Duration, stream);
		}

		void ReadProp (Chunk prop, StreamInfo stream, ref long id3)
		{
			Seek (prop.DataStart);
			if (prop.Size < 4 || ReadBlock (4) != "SND ")
				return;

			foreach (var chunk in Chunks (prop.DataStart + 4, prop.DataEnd)) {
				Seek (chunk.DataStart);
				switch (chunk.Id) {
				case "FS  ":
					if (chunk.Size >= 4)
						stream.SampleRate = (int)ReadBlock (4).ToUInt ();
					break;
				case "CHNL":
					if (chunk.Size >= 2)
						stream.Channels = ReadBlock (2).ToUShort ();
					break;
				case "CMPR":
					if (chunk.Size >= 4)
						stream.Compression = ReadBlock (4).ToString (StringType.Latin1);
					break;
				case "ID3 ":
					if (id3 < 0)
						id3 = chunk.DataStart;
					break;
				}
			}
		}

		void ReadDiin (Chunk diin)
		{
			string title = null;
			string artist = null;
			foreach (var chunk in Chunks (diin.DataStart, diin.DataEnd)) {
				if (chunk.Id != "DITI" && chunk.Id != "DIAR")
					continue;

				if (chunk.Size < 4)
					continue;

				Seek (chunk.DataStart);
				long count = Math.Min (Math.Min (ReadBlock (4).ToUInt (), chunk.Size - 4), max_text_length);
				string text = DiinTag.Decode (ReadBlock ((int)count));
				if (chunk.Id == "DITI")
					title = text;
				else
					artist = text;
			}

			if (title != null || artist != null)
				diin_tag = new DiinTag (title, artist);
		}

		/// <summary>
		///    Walks the chunks between two positions. A chunk running
		///    past <paramref name="end" /> marks the file as corrupt and
		///    ends the walk.
		/// </summary>
		System.Collections.Generic.IEnumerable<Chunk> Chunks (long start, long end)
		{
			long position = start;
			while (position + 12 <= end) {
				Seek (position);
				ByteVector header = ReadBlock (12);
				if (header.Count < 12)
					yield break;

				var chunk = new Chunk {
					Id = header.Mid (0, 4).ToString (StringType.Latin1),
					DataStart = position + 12,
					Size = (long)header.Mid (4, 8).ToULong ()
				};

				if (chunk.Size < 0 || chunk.DataEnd > end) {
					MarkAsCorrupt ($"The DSDIFF chunk \"{chunk.Id}\" runs past the end of its parent.");
					yield break;
				}

				yield return chunk;
				position = chunk.DataEnd + (chunk.Size & 1);
			}
		}

		#endregion

		struct Chunk
		{
			public string Id;
			public long DataStart;
			public long Size;
			public long DataEnd => DataStart + Size;
		}

		/// <summary>
		///    The audio properties gathered from the chunks.
		/// </summary>
		sealed class StreamInfo : IAudioCodec, ILosslessAudioCodec
		{
			public int SampleRate;
			public int Channels;
			public string Compression = "DSD ";
			public long DataSize;
			public uint DstFrames;
			public ushort DstFrameRate;

			public TimeSpan Duration {
				get {
					if (Compression == "DST ")
						return DstFrameRate == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds (DstFrames / (double)DstFrameRate);

					return SampleRate == 0 || Channels == 0 ? TimeSpan.Zero :
						TimeSpan.FromSeconds (DataSize * 8.0 / Channels / SampleRate);
				}
			}

			public MediaTypes MediaTypes => MediaTypes.Audio;

			public string Description => Compression == "DST " ? "DSDIFF DST Audio" : "DSDIFF DSD Audio";

			public int AudioBitrate {
				get {
					double seconds = Duration.TotalSeconds;
					return seconds <= 0 ? 0 : (int)(DataSize * 8 / seconds / 1000 + 0.5);
				}
			}

			public int AudioSampleRate => SampleRate;

			public int AudioChannels => Channels;

			public int BitsPerSample => 1;
		}
	}
}
