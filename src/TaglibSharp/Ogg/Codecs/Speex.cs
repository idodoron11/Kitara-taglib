//
// Speex.cs:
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

namespace TagLib.Ogg.Codecs
{
	/// <summary>
	///    This class extends <see cref="Codec" /> and implements <see
	///    cref="IAudioCodec" /> to provide support for processing Ogg
	///    Speex bitstreams.
	/// </summary>
	/// <remarks>
	///    <para>The first packet is the 80-byte Speex header. The second
	///    packet is a Vorbis comment with no codec prefix and no framing
	///    bit (Speex manual, "Ogg file format").</para>
	///    <para>This codec is not built into <see cref="Codec.GetCodec" />;
	///    register <see cref="FromPacket" /> with <see
	///    cref="Codec.AddCodecProvider" />, or call <see
	///    cref="AdditionalFormats.Register" />.</para>
	/// </remarks>
	public class Speex : Codec, IAudioCodec
	{
		#region Private Static Fields

		/// <summary>
		///    Contains the "Speex   " signature that begins the header.
		/// </summary>
		static readonly ByteVector magic_signature = "Speex   ";

		/// <summary>
		///    The size of the Speex header packet, in bytes.
		/// </summary>
		const int header_size = 80;

		#endregion



		#region Private Fields

		HeaderPacket header;

		ByteVector comment_data;

		#endregion



		#region Constructors

		Speex ()
		{
		}

		#endregion



		#region Public Methods

		/// <summary>
		///    Reads an Ogg packet that has been encountered in the
		///    stream.
		/// </summary>
		/// <param name="packet">
		///    A <see cref="ByteVector" /> object containing a packet to
		///    be read by the current instance.
		/// </param>
		/// <param name="index">
		///    A <see cref="int" /> value containing the index of the
		///    packet in the stream.
		/// </param>
		/// <returns>
		///    <see langword="true" /> if the codec has read all the
		///    necessary packets for the stream and does not need to be
		///    called again, typically once the comment packet has been
		///    read; otherwise <see langword="false" />.
		/// </returns>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="packet" /> is <see langword="null" />.
		/// </exception>
		/// <exception cref="ArgumentOutOfRangeException">
		///    <paramref name="index" /> is less than zero.
		/// </exception>
		/// <exception cref="CorruptFileException">
		///    The first packet is not a Speex header.
		/// </exception>
		public override bool ReadPacket (ByteVector packet, int index)
		{
			if (packet == null)
				throw new ArgumentNullException (nameof (packet));

			if (index < 0)
				throw new ArgumentOutOfRangeException (nameof (index), "index must be at least zero.");

			if (index == 0) {
				if (!IsHeader (packet))
					throw new CorruptFileException ("Stream does not begin with a Speex header.");

				header = new HeaderPacket (packet);
				return false;
			}

			comment_data = packet;
			return true;
		}

		/// <summary>
		///    Computes the duration of the stream using the first and
		///    last granular positions of the stream.
		/// </summary>
		/// <param name="firstGranularPosition">
		///    A <see cref="long" /> value containing the first granular
		///    position of the stream.
		/// </param>
		/// <param name="lastGranularPosition">
		///    A <see cref="long" /> value containing the last granular
		///    position of the stream.
		/// </param>
		/// <returns>
		///    A <see cref="TimeSpan" /> value containing the duration
		///    of the stream.
		/// </returns>
		public override TimeSpan GetDuration (long firstGranularPosition, long lastGranularPosition)
		{
			return header.rate == 0 ? TimeSpan.Zero :
				TimeSpan.FromSeconds ((lastGranularPosition - firstGranularPosition) / (double)header.rate);
		}

		/// <summary>
		///    Replaces the comment packet in a collection of packets
		///    with the rendered version of a Xiph comment or inserts a
		///    comment packet if the stream lacks one.
		/// </summary>
		/// <param name="packets">
		///    A <see cref="ByteVectorCollection" /> object containing
		///    a collection of packets.
		/// </param>
		/// <param name="comment">
		///    A <see cref="XiphComment" /> object to store the rendered
		///    version of in <paramref name="packets" />.
		/// </param>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="packets" /> or <paramref name="comment"
		///    /> is <see langword="null" />.
		/// </exception>
		public override void SetCommentPacket (ByteVectorCollection packets, XiphComment comment)
		{
			if (packets == null)
				throw new ArgumentNullException (nameof (packets));

			if (comment == null)
				throw new ArgumentNullException (nameof (comment));

			// The comment is always the second packet; Speex has no
			// framing bit.
			ByteVector data = comment.Render (false);
			if (packets.Count > 1)
				packets[1] = data;
			else
				packets.Add (data);
		}

		#endregion



		#region Public Properties

		/// <summary>
		///    Gets the nominal bitrate of the audio represented by the
		///    current instance.
		/// </summary>
		/// <value>
		///    A <see cref="int" /> value containing the bitrate in
		///    kilobits per second, or 0 when the header leaves it
		///    unspecified.
		/// </value>
		public int AudioBitrate {
			get { return header.bitrate > 0 ? (int)(header.bitrate / 1000f + 0.5) : 0; }
		}

		/// <summary>
		///    Gets the sample rate of the audio represented by the
		///    current instance.
		/// </summary>
		/// <value>
		///    A <see cref="int" /> value containing the sample rate of
		///    the audio represented by the current instance.
		/// </value>
		public int AudioSampleRate {
			get { return header.rate; }
		}

		/// <summary>
		///    Gets the number of channels in the audio represented by
		///    the current instance.
		/// </summary>
		/// <value>
		///    A <see cref="int" /> value containing the number of
		///    channels in the audio represented by the current
		///    instance.
		/// </value>
		public int AudioChannels {
			get { return header.channels; }
		}

		/// <summary>
		///    Gets the types of media represented by the current
		///    instance.
		/// </summary>
		/// <value>
		///    Always <see cref="MediaTypes.Audio" />.
		/// </value>
		public override MediaTypes MediaTypes {
			get { return MediaTypes.Audio; }
		}

		/// <summary>
		///    Gets the raw Xiph comment data contained in the codec.
		/// </summary>
		/// <value>
		///    A <see cref="ByteVector" /> object containing a raw Xiph
		///    comment or <see langword="null"/> if none was found.
		/// </value>
		public override ByteVector CommentData {
			get { return comment_data; }
		}

		/// <summary>
		///    Gets a text description of the media represented by the
		///    current instance.
		/// </summary>
		/// <value>
		///    A <see cref="string" /> object containing a description
		///    of the media represented by the current instance.
		/// </value>
		public override string Description {
			get { return $"Speex Version {header.version_id} Audio"; }
		}

		#endregion



		#region Public Static Methods

		/// <summary>
		///    Implements the <see cref="T:CodecProvider" /> delegate to
		///    provide support for recognizing a Speex stream from the
		///    header packet.
		/// </summary>
		/// <param name="packet">
		///    A <see cref="ByteVector" /> object containing the stream
		///    header packet.
		/// </param>
		/// <returns>
		///    A <see cref="Codec"/> object containing a codec capable
		///    of parsing the stream of <see langref="null" /> if the
		///    stream is not a Speex stream.
		/// </returns>
		public static Codec FromPacket (ByteVector packet)
		{
			return IsHeader (packet) ? new Speex () : null;
		}

		#endregion



		#region Private Static Methods

		static bool IsHeader (ByteVector packet)
		{
			return packet != null && packet.Count >= header_size && packet.StartsWith (magic_signature);
		}

		#endregion

		/// <summary>
		///    The fields of the Speex header that the codec reports.
		///    All integers are 32-bit little-endian.
		/// </summary>
		struct HeaderPacket
		{
			public int version_id;
			public int rate;
			public int channels;
			public int bitrate;

			public HeaderPacket (ByteVector data)
			{
				// 0: "Speex   ", 8: version string (20 bytes),
				// 28: version id, 32: header size, 36: rate,
				// 40: mode, 44: mode bitstream version,
				// 48: channels, 52: bitrate (-1 = unknown).
				version_id = (int)data.Mid (28, 4).ToUInt (false);
				rate = (int)data.Mid (36, 4).ToUInt (false);
				channels = (int)data.Mid (48, 4).ToUInt (false);
				bitrate = (int)data.Mid (52, 4).ToUInt (false);
			}
		}
	}
}
