//
// OggFlac.cs:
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
	///    cref="IAudioCodec" /> to provide support for processing FLAC
	///    bitstreams in Ogg (the xiph.org "FLAC to Ogg mapping").
	/// </summary>
	/// <remarks>
	///    <para>The first packet is "\x7FFLAC", the mapping version, a
	///    16-bit big-endian count of the header packets that follow (0 =
	///    unknown), "fLaC" and the STREAMINFO metadata block. Every
	///    following header packet is one FLAC metadata block; the
	///    VORBIS_COMMENT block (type 4) holds the comment, with no
	///    framing bit.</para>
	///    <para>This codec is not built into <see cref="Codec.GetCodec" />;
	///    register <see cref="FromPacket" /> with <see
	///    cref="Codec.AddCodecProvider" />, or call <see
	///    cref="AdditionalFormats.Register" />.</para>
	/// </remarks>
	public class OggFlac : Codec, IAudioCodec, ILosslessAudioCodec
	{
		#region Private Static Fields

		/// <summary>
		///    Contains the "\x7FFLAC" signature of the first packet.
		/// </summary>
		static readonly ByteVector magic_signature = new ByteVector (0x7F, (byte)'F', (byte)'L', (byte)'A', (byte)'C');

		/// <summary>
		///    The size of the first packet: the 13-byte mapping header
		///    plus the STREAMINFO block (4-byte header, 34-byte body).
		/// </summary>
		const int first_packet_size = 51;

		/// <summary>
		///    The FLAC metadata block type of a Vorbis comment.
		/// </summary>
		const int vorbis_comment_type = 4;

		/// <summary>
		///    The largest metadata block body (24-bit length).
		/// </summary>
		const int max_block_size = 0xFFFFFF;

		#endregion



		#region Private Fields

		int header_count;

		int sample_rate;

		int channels;

		int bits_per_sample;

		ByteVector comment_data;

		#endregion



		#region Constructors

		OggFlac ()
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
		///    <see langword="true" /> once the comment block or the last
		///    metadata block has been read; otherwise <see
		///    langword="false" />.
		/// </returns>
		/// <exception cref="ArgumentNullException">
		///    <paramref name="packet" /> is <see langword="null" />.
		/// </exception>
		/// <exception cref="ArgumentOutOfRangeException">
		///    <paramref name="index" /> is less than zero.
		/// </exception>
		/// <exception cref="CorruptFileException">
		///    The first packet is not an Ogg FLAC header.
		/// </exception>
		public override bool ReadPacket (ByteVector packet, int index)
		{
			if (packet == null)
				throw new ArgumentNullException (nameof (packet));

			if (index < 0)
				throw new ArgumentOutOfRangeException (nameof (index), "index must be at least zero.");

			if (index == 0) {
				if (!IsHeader (packet))
					throw new CorruptFileException ("Stream does not begin with an Ogg FLAC header.");

				ReadHeader (packet);
				return false;
			}

			// An audio frame (sync code 0xFFF8) ends the header packets.
			if (packet.Count < 4 || packet[0] == 0xFF)
				return true;

			if ((packet[0] & 0x7F) == vorbis_comment_type) {
				comment_data = packet.Mid (4);
				return true;
			}

			bool last_block = (packet[0] & 0x80) != 0;
			return last_block || (header_count != 0 && index >= header_count);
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
			return sample_rate == 0 ? TimeSpan.Zero :
				TimeSpan.FromSeconds ((lastGranularPosition - firstGranularPosition) / (double)sample_rate);
		}

		/// <summary>
		///    Replaces the VORBIS_COMMENT packet in a collection of
		///    packets with the rendered version of a Xiph comment, or
		///    inserts one after the first packet if the stream lacks
		///    one.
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
		/// <exception cref="NotSupportedException">
		///    The rendered comment is larger than a FLAC metadata block
		///    can hold.
		/// </exception>
		public override void SetCommentPacket (ByteVectorCollection packets, XiphComment comment)
		{
			if (packets == null)
				throw new ArgumentNullException (nameof (packets));

			if (comment == null)
				throw new ArgumentNullException (nameof (comment));

			ByteVector body = comment.Render (false);
			if (body.Count > max_block_size)
				throw new NotSupportedException ("The comment is larger than a FLAC metadata block can hold.");

			for (int i = 1; i < packets.Count; i++) {
				ByteVector packet = packets[i];
				if (packet.Count < 4 || packet[0] == 0xFF)
					break;

				if ((packet[0] & 0x7F) == vorbis_comment_type) {
					ByteVector block = BlockHeader (body.Count, (packet[0] & 0x80) != 0);
					block.Add (body);
					packets[i] = block;
					return;
				}
			}

			// No comment block: insert one as the first header packet,
			// as the mapping requires, and count it in the first packet
			// when the count is known.
			bool last = packets.Count < 2 || packets[1].Count < 4 || packets[1][0] == 0xFF;
			ByteVector inserted = BlockHeader (body.Count, last);
			inserted.Add (body);
			packets.Insert (1, inserted);

			ByteVector first = packets[0];
			first[13] &= 0x7F; // STREAMINFO is no longer the last block
			if (header_count != 0) {
				header_count++;
				first[7] = (byte)(header_count >> 8);
				first[8] = (byte)header_count;
			}
		}

		#endregion



		#region Public Properties

		/// <summary>
		///    Gets the bitrate of the audio represented by the current
		///    instance.
		/// </summary>
		/// <value>
		///    Always 0: the header does not give it.
		/// </value>
		public int AudioBitrate {
			get { return 0; }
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
			get { return sample_rate; }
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
			get { return channels; }
		}

		/// <summary>
		///    Gets the number of bits per sample in the audio
		///    represented by the current instance.
		/// </summary>
		/// <value>
		///    A <see cref="int" /> value containing the number of bits
		///    per sample in the audio represented by the current
		///    instance.
		/// </value>
		public int BitsPerSample {
			get { return bits_per_sample; }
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
		///    A <see cref="ByteVector" /> object containing the raw Xiph
		///    comment, or an empty comment when the stream has none.
		/// </value>
		public override ByteVector CommentData {
			get { return comment_data ?? new XiphComment ().Render (false); }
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
			get { return "Ogg FLAC Audio"; }
		}

		#endregion



		#region Public Static Methods

		/// <summary>
		///    Implements the <see cref="T:CodecProvider" /> delegate to
		///    provide support for recognizing an Ogg FLAC stream from
		///    the header packet.
		/// </summary>
		/// <param name="packet">
		///    A <see cref="ByteVector" /> object containing the stream
		///    header packet.
		/// </param>
		/// <returns>
		///    A <see cref="Codec"/> object containing a codec capable
		///    of parsing the stream of <see langref="null" /> if the
		///    stream is not an Ogg FLAC stream.
		/// </returns>
		public static Codec FromPacket (ByteVector packet)
		{
			return IsHeader (packet) ? new OggFlac () : null;
		}

		#endregion



		#region Private Methods

		void ReadHeader (ByteVector packet)
		{
			header_count = (int)packet.Mid (7, 2).ToUInt (true);

			// STREAMINFO body starts at 17; bytes 10-13 of it hold
			// 20 bits of sample rate, 3 of channels - 1 and 5 of
			// bits per sample - 1.
			int b = 17 + 10;
			sample_rate = (packet[b] << 12) | (packet[b + 1] << 4) | (packet[b + 2] >> 4);
			channels = ((packet[b + 2] >> 1) & 0x07) + 1;
			bits_per_sample = (((packet[b + 2] & 0x01) << 4) | (packet[b + 3] >> 4)) + 1;
		}

		#endregion



		#region Private Static Methods

		static bool IsHeader (ByteVector packet)
		{
			return packet != null && packet.Count >= first_packet_size
				&& packet.StartsWith (magic_signature)
				&& packet.ContainsAt ("fLaC", 9);
		}

		static ByteVector BlockHeader (int length, bool last)
		{
			ByteVector header = ByteVector.FromUInt ((uint)length);
			header[0] = (byte)(vorbis_comment_type | (last ? 0x80 : 0));
			return header;
		}

		#endregion
	}
}
