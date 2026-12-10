//
// DiinTag.cs: The title and artist of a DSDIFF "DIIN" chunk.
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
using System.Text;

namespace TagLib.Dsdiff
{
	/// <summary>
	///    This class extends <see cref="Tag" /> to give the title
	///    ("DITI") and artist ("DIAR") of a DSDIFF "DIIN" (edited master
	///    information) chunk. It is read only: changes are not saved.
	/// </summary>
	/// <remarks>
	///    TagLib# has no <see cref="TagTypes" /> value for this chunk, so
	///    <see cref="TagTypes" /> is <see cref="TagTypes.None" />; reach
	///    it through <see cref="File.DiinTag" />.
	/// </remarks>
	public class DiinTag : Tag
	{
		static readonly Encoding strict_utf8 = new UTF8Encoding (false, true);

		string title;

		string artist;

		/// <summary>
		///    Constructs and initializes a new instance of <see
		///    cref="DiinTag" />.
		/// </summary>
		/// <param name="title">
		///    The "DITI" text, or <see langword="null" />.
		/// </param>
		/// <param name="artist">
		///    The "DIAR" text, or <see langword="null" />.
		/// </param>
		public DiinTag (string title, string artist)
		{
			this.title = title;
			this.artist = artist;
		}

		/// <summary>
		///    Gets the tag types contained in the current instance.
		/// </summary>
		/// <value>
		///    Always <see cref="TagTypes.None" />.
		/// </value>
		public override TagTypes TagTypes {
			get { return TagTypes.None; }
		}

		/// <summary>
		///    Gets and sets the title ("DITI").
		/// </summary>
		public override string Title {
			get { return title; }
			set { title = value; }
		}

		/// <summary>
		///    Gets and sets the performers: the "DIAR" artist.
		/// </summary>
		public override string[] Performers {
			get { return string.IsNullOrEmpty (artist) ? new string[0] : new[] { artist }; }
			set { artist = value == null || value.Length == 0 ? null : value[0]; }
		}

		/// <summary>
		///    Gets the "DIAR" artist as it is stored.
		/// </summary>
		public string Artist {
			get { return artist; }
		}

		/// <summary>
		///    Clears the values stored in the current instance.
		/// </summary>
		public override void Clear ()
		{
			title = null;
			artist = null;
		}

		/// <summary>
		///    Decodes a "DITI" or "DIAR" text: the spec says ASCII; UTF-8
		///    is accepted, and other bytes are read as Latin-1.
		/// </summary>
		internal static string Decode (ByteVector data)
		{
			byte[] bytes = data.Data;
			int length = Array.IndexOf (bytes, (byte)0);
			if (length < 0)
				length = bytes.Length;

			try {
				return strict_utf8.GetString (bytes, 0, length);
			} catch (DecoderFallbackException) {
				return data.Mid (0, length).ToString (StringType.Latin1);
			}
		}
	}
}
