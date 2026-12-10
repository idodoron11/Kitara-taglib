//
// AdditionalFormats.cs:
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

namespace TagLib
{
	/// <summary>
	///    Registers the formats that are not built into <see
	///    cref="FileTypes" /> or <see cref="Ogg.Codec" />, through the
	///    public extension points (<see cref="Ogg.Codec.AddCodecProvider"
	///    />, <see cref="FileTypes.Register" /> and <see
	///    cref="File.AddFileTypeResolver" />).
	/// </summary>
	/// <remarks>
	///    Every type is named directly, so trimming and Native AOT keep
	///    the constructors that <see cref="File.Create(string)" /> calls.
	/// </remarks>
	public static class AdditionalFormats
	{
		static readonly object sync = new object ();

		static bool registered;

		/// <summary>
		///    Registers every additional format. Safe to call more than
		///    once and from several threads; only the first call has an
		///    effect.
		/// </summary>
		public static void Register ()
		{
			lock (sync) {
				if (registered)
					return;

				registered = true;

				Ogg.Codec.AddCodecProvider (Ogg.Codecs.Speex.FromPacket);
				Ogg.Codec.AddCodecProvider (Ogg.Codecs.OggFlac.FromPacket);
				File.AddFileTypeResolver (ResolveSpeex);
				FileTypes.Register (typeof (Dsdiff.File));
			}
		}

		/// <summary>
		///    Opens ".spx" files as Ogg files.
		/// </summary>
		static File ResolveSpeex (File.IFileAbstraction abstraction, string mimetype, ReadStyle style)
		{
			if (mimetype != "taglib/spx")
				return null;

			return WithMimeType (new Ogg.File (abstraction, style), mimetype);
		}

		static File WithMimeType (File file, string mimetype)
		{
			file.MimeType = mimetype;
			return file;
		}
	}
}
