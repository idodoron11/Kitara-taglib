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
	///    Call <see cref="Register" /> before the first <see
	///    cref="File.Create(string)" />: until then these formats open as
	///    unsupported (or, for ".spx", fail).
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
				FileTypes.Register (typeof (Ac3.File));
				FileTypes.Register (typeof (OptimFrog.File));
				FileTypes.Register (typeof (Tak.File));
				FileTypes.Register (typeof (Tta.File));
				FileTypes.Register (typeof (Dsdiff.File));
				File.AddFileTypeResolver (ResolveDsd);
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

		/// <summary>
		///    Opens ".dsd" files by their content: "DSD " at the start is
		///    a DSF file, "FRM8" a DSDIFF file. Anything else is left to
		///    the mime table, which has no ".dsd" entry.
		/// </summary>
		static File ResolveDsd (File.IFileAbstraction abstraction, string mimetype, ReadStyle style)
		{
			if (mimetype != "taglib/dsd")
				return null;

			var magic = new byte[4];
			var stream = abstraction.ReadStream;
			try {
				stream.Position = 0;
				int read = 0;
				while (read < magic.Length) {
					int n = stream.Read (magic, read, magic.Length - read);
					if (n <= 0)
						break;
					read += n;
				}
			} finally {
				abstraction.CloseStream (stream);
			}

			var id = new ByteVector (magic);
			if (id == Dsf.File.FileIdentifier)
				return WithMimeType (new Dsf.File (abstraction, style), mimetype);

			if (id == Dsdiff.File.FileIdentifier)
				return WithMimeType (new Dsdiff.File (abstraction, style), mimetype);

			return null;
		}

		static File WithMimeType (File file, string mimetype)
		{
			file.MimeType = mimetype;
			return file;
		}
	}
}
