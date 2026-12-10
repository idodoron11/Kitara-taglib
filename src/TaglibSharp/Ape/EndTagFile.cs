//
// EndTagFile.cs: Provides tagging for audio files whose only tag is an
// APEv2 tag at the end of the file.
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
using System.Globalization;

namespace TagLib.Ape
{
	/// <summary>
	///    This abstract class provides tagging for audio files whose only
	///    tag is an APEv2 tag at the end of the file (TAK, TTA,
	///    OptimFROG, AC3).
	/// </summary>
	/// <remarks>
	///    <para>A trailing ID3v1 tag and a Lyrics3 v2 block before it
	///    are stepped over to find the APEv2 tag, and left in place when
	///    saving. Any other tag in the file, such as an ID3v2 tag at its
	///    start, is not read and not reported.</para>
	///    <para>Audio properties are not read: <see cref="Properties" />
	///    is <see langword="null" /> unless a subclass reads them.</para>
	/// </remarks>
	public abstract class EndTagFile : TagLib.File
	{
		#region Private Fields

		/// <summary>
		///    The ID3v1 tag's identifier.
		/// </summary>
		static readonly ReadOnlyByteVector Id3v1Identifier = "TAG";

		/// <summary>
		///    The size of an ID3v1 tag.
		/// </summary>
		const int Id3v1Size = 128;

		/// <summary>
		///    The Lyrics3 v2 block's start and end markers.
		/// </summary>
		static readonly ReadOnlyByteVector Lyrics3Begin = "LYRICSBEGIN";
		static readonly ReadOnlyByteVector Lyrics3v2End = "LYRICS200";

		/// <summary>
		///    The size of the Lyrics3 v2 trailer: a six digit size and
		///    "LYRICS200".
		/// </summary>
		const int Lyrics3v2TrailerSize = 15;

		Tag tag;

		Properties properties;

		/// <summary>
		///    Where the APEv2 tag starts, or where one would be
		///    written.
		/// </summary>
		long tag_start;

		/// <summary>
		///    Where the APEv2 tag ends: the start of any trailing
		///    Lyrics3 v2 block and ID3v1 tag, else the end of the file.
		/// </summary>
		long tag_end;

		#endregion



		#region Constructors

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="EndTagFile" /> for a specified path in the local
		///    file system and specified read style.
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
		protected EndTagFile (string path, ReadStyle propertiesStyle)
			: base (path)
		{
			Read (propertiesStyle);
		}

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="EndTagFile" /> for a specified file abstraction and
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
		protected EndTagFile (IFileAbstraction abstraction, ReadStyle propertiesStyle)
			: base (abstraction)
		{
			Read (propertiesStyle);
		}

		#endregion



		#region Public Properties

		/// <summary>
		///    Gets the file's APEv2 tag, created (but not written) if
		///    the file has none.
		/// </summary>
		public override TagLib.Tag Tag {
			get { return GetTag (TagTypes.Ape, true); }
		}

		/// <summary>
		///    Gets the media properties of the file, or <see
		///    langword="null" /> when they are not read.
		/// </summary>
		public override Properties Properties {
			get { return properties; }
		}

		#endregion



		#region Public Methods

		/// <summary>
		///    Saves the APEv2 tag in place of the one read (before any
		///    Lyrics3 v2 block and ID3v1 tag), or removes it when it is
		///    empty.
		/// </summary>
		public override void Save ()
		{
			PreSave ();
			Mode = AccessMode.Write;
			try {
				var data = tag == null || tag.IsEmpty ? new ByteVector () : tag.Render ();
				Insert (data, tag_start, tag_end - tag_start);
				tag_end = tag_start + data.Count;
				InvariantEndPosition = tag_start;
				TagTypesOnDisk = data.Count > 0 ? TagTypes.Ape : TagTypes.None;
			} finally {
				Mode = AccessMode.Closed;
			}
		}

		/// <summary>
		///    Removes a set of tag types from the current instance.
		/// </summary>
		/// <param name="types">
		///    A bitwise combined <see cref="TagTypes" /> value
		///    containing tag types to be removed from the file. Only
		///    <see cref="TagTypes.Ape" /> has an effect.
		/// </param>
		public override void RemoveTags (TagTypes types)
		{
			if ((types & TagTypes.Ape) != 0)
				tag = null;
		}

		/// <summary>
		///    Gets the file's APEv2 tag.
		/// </summary>
		/// <param name="type">
		///    A <see cref="TagTypes" /> value: only <see
		///    cref="TagTypes.Ape" /> gives a tag.
		/// </param>
		/// <param name="create">
		///    Whether to create the APEv2 tag if the file has none.
		/// </param>
		/// <returns>
		///    The APEv2 tag, or <see langword="null" /> for any other
		///    type or when there is none and <paramref name="create" />
		///    is <see langword="false" />.
		/// </returns>
		public override TagLib.Tag GetTag (TagTypes type, bool create)
		{
			if (type != TagTypes.Ape)
				return null;

			if (tag == null && create)
				tag = new Tag ();

			return tag;
		}

		#endregion



		#region Protected Methods

		/// <summary>
		///    Reads the audio properties of the file.
		/// </summary>
		/// <param name="start">
		///    The position where the file's audio data may start.
		/// </param>
		/// <param name="end">
		///    The position where the file's audio data ends (the start
		///    of its trailing tags).
		/// </param>
		/// <param name="propertiesStyle">
		///    The level of accuracy asked for.
		/// </param>
		/// <returns>
		///    The properties, or <see langword="null" />: the default
		///    does not read any.
		/// </returns>
		protected virtual Properties ReadProperties (long start, long end, ReadStyle propertiesStyle)
		{
			return null;
		}

		#endregion



		#region Private Methods

		void Read (ReadStyle propertiesStyle)
		{
			Mode = AccessMode.Read;
			try {
				tag_end = Length;
				SkipId3v1 ();
				SkipLyrics3v2 ();
				tag_start = tag_end;
				ReadApeTag ();

				InvariantStartPosition = 0;
				InvariantEndPosition = tag_start;
				TagTypesOnDisk = tag != null ? TagTypes.Ape : TagTypes.None;

				properties = (propertiesStyle & ReadStyle.Average) != 0 ?
					ReadProperties (0, tag_start, propertiesStyle) :
					null;
			} finally {
				Mode = AccessMode.Closed;
			}
		}

		void SkipId3v1 ()
		{
			if (tag_end < Id3v1Size)
				return;

			Seek (tag_end - Id3v1Size);
			if (ReadBlock (Id3v1Identifier.Count) == Id3v1Identifier)
				tag_end -= Id3v1Size;
		}

		void SkipLyrics3v2 ()
		{
			if (tag_end < Lyrics3v2TrailerSize)
				return;

			Seek (tag_end - Lyrics3v2TrailerSize);
			var trailer = ReadBlock (Lyrics3v2TrailerSize);
			if (trailer.Mid (6) != Lyrics3v2End)
				return;

			// The six digit size counts from "LYRICSBEGIN" to
			// the trailer.
			if (!long.TryParse (trailer.Mid (0, 6).ToString (StringType.Latin1),
				NumberStyles.None, CultureInfo.InvariantCulture, out var size))
				return;

			var start = tag_end - Lyrics3v2TrailerSize - size;
			if (size < Lyrics3Begin.Count || start < 0)
				return;

			Seek (start);
			if (ReadBlock (Lyrics3Begin.Count) == Lyrics3Begin)
				tag_end = start;
		}

		void ReadApeTag ()
		{
			if (tag_end < Footer.Size)
				return;

			Seek (tag_end - Footer.Size);
			var data = ReadBlock ((int)Footer.Size);
			if (!data.StartsWith (Footer.FileIdentifier))
				return;

			var footer = new Footer (data);
			var start = tag_end - footer.CompleteTagSize;
			if ((footer.Flags & FooterFlags.IsHeader) != 0 || footer.TagSize < Footer.Size || start < 0) {
				MarkAsCorrupt ("The APEv2 tag's footer gives an impossible size.");
				return;
			}

			tag = new Tag (this, tag_end - Footer.Size);
			tag_start = start;
		}

		#endregion
	}
}
