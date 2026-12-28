using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>O que o FFmpeg diz de um arquivo antes de converter.</summary>
    sealed class MediaInfo
    {
        public double Seconds;
        public string Video = "",
            Pixels = "",
            Audio = "";
        public bool Cover,
            Deep;

        public static MediaInfo Parse(string report)
        {
            var m = new MediaInfo();
            int cut = report.IndexOf("Output #", StringComparison.Ordinal);
            if (cut > 0)
                report = report.Substring(0, cut);
            var d = Regex.Match(report, @"Duration: (\d+):(\d+):(\d+\.?\d*)");
            if (d.Success)
                m.Seconds =
                    int.Parse(d.Groups[1].Value) * 3600
                    + int.Parse(d.Groups[2].Value) * 60
                    + double.Parse(d.Groups[3].Value, CultureInfo.InvariantCulture);
            foreach (Match v in Regex.Matches(report, @"Stream #0:\d+.*?: Video: (\w+)(.*)"))
                if (v.Value.Contains("(attached pic)"))
                    m.Cover = true;
                else if (m.Video == "")
                {
                    m.Video = v.Groups[1].Value;
                    var p = Regex.Match(
                        v.Groups[2].Value,
                        @"\b(yuv\w+|rgb\w*|bgr\w*|[ab]{0,1}gbr\w*|rgba\w*|bgra\w*|argb|abgr|gray\w*|ya\w+|pal8|mono\w+)"
                    );
                    m.Pixels = p.Success ? p.Value : "";
                }
            var a = Regex.Match(report, @"Stream #0:\d+.*?: Audio: (\w+)(.*)");
            if (a.Success)
            {
                m.Audio = a.Groups[1].Value;
                m.Deep =
                    Regex.IsMatch(a.Groups[2].Value, @"\bs32p?\b|\bfltp?\b")
                    && (m.Audio.StartsWith("pcm") || m.Audio == "flac" || m.Audio == "alac");
            }
            return m;
        }

        public bool Alpha
        {
            get { return Regex.IsMatch(Pixels, @"^(yuva|rgba|bgra|argb|abgr|gbrap|ya|pal8)"); }
        }
    }

    /// <summary>Opções do FFmpeg por formato: copia sem mexer quando dá e, quando não dá, usa qualidade alta.</summary>
    static class FfmpegRecipe
    {
        const string Even = "scale=trunc(iw/2)*2:trunc(ih/2)*2"; // MP4 e WebM não aceitam medida ímpar
        const string White = "[0:v]format=rgba,split[a][b];[a]drawbox=c=white:t=fill:replace=1[w];[w][b]overlay=format=auto";

        /// <summary>Cada item é uma passada. "{palette}" é um arquivo de apoio.</summary>
        public static string[] For(string format, MediaInfo m, bool still)
        {
            switch (format)
            {
                case "mp4":
                    return One(
                        Picture(m, m.Video == "h264" && m.Pixels.StartsWith("yuv420p") && !m.Pixels.Contains("10"))
                            + Sound(m, new[] { "aac", "mp3" }, "aac -b:a 320k")
                            + " -movflags +faststart"
                    );
                case "mov":
                    return One(
                        Picture(m, m.Video == "h264" || m.Video == "hevc" || m.Video == "prores")
                            + Sound(m, new[] { "aac", "alac", "pcm_s16le", "pcm_s24le" }, "pcm_s16le")
                            + (m.Video == "hevc" ? " -tag:v hvc1" : "")
                    );
                case "mkv":
                    return One(
                        "-map 0:V? -map 0:a? -map 0:s? -c copy" + (Has(m.Video, "hevc", "h264", "av1", "vp9", "vp8") ? " -c:s srt" : "")
                    );
                case "webm":
                    return One(
                        "-map 0:V:0 -map 0:a:0? "
                            + (
                                Has(m.Video, "vp9", "vp8", "av1")
                                    ? "-c:v copy"
                                    : "-vf "
                                        + Even
                                        + " -c:v libvpx-vp9 -crf 18 -b:v 0 -deadline good -cpu-used 4 -row-mt 1 -tile-columns 2 -pix_fmt yuv420p"
                            )
                            + Sound(m, new[] { "opus", "vorbis" }, "libopus -b:a 256k")
                    );
                case "gif":
                    string size = "fps=20,scale='min(960,iw)':-2:flags=lanczos";
                    return new[]
                    {
                        "-map 0:V:0 -vf \"" + size + ",palettegen=stats_mode=diff\" -update 1 -frames:v 1 {palette}",
                        "-i {palette} -lavfi \"[0:V:0]" + size + "[x];[x][1:v]paletteuse=dither=sierra2_4a:diff_mode=rectangle\" -loop 0",
                    };
                case "mp3":
                    return One(Tune(m, true) + "-c:a libmp3lame -b:a 320k -id3v2_version 3");
                case "m4a":
                    return One(Tune(m, true) + (m.Audio == "aac" ? "-c:a copy" : "-c:a aac -b:a 320k") + " -movflags +faststart");
                case "flac":
                    return One(Tune(m, true) + "-c:a flac -compression_level 8");
                case "wav":
                    return One(Tune(m, false) + "-c:a " + (m.Deep ? "pcm_s24le" : "pcm_s16le") + " -rf64 auto");
                case "opus":
                    return One(Tune(m, false) + (m.Audio == "opus" ? "-c:a copy" : "-c:a libopus -b:a 256k"));
                case "ogg":
                    return One(Tune(m, false) + (m.Audio == "vorbis" ? "-c:a copy" : "-c:a libvorbis -q:a 9"));
                case "png":
                    return One("-map 0:V:0 -frames:v 1 -update 1 -compression_level 9");
                case "jpg":
                    return One(
                        (m.Alpha ? "-filter_complex \"" + White + "\"" : "-map 0:V:0")
                            + " -frames:v 1 -update 1 -c:v mjpeg -q:v 1 -qmin 1 -pix_fmt yuvj444p"
                    );
                case "webp":
                    return One(
                        "-map 0:V:0 -frames:v 1 -c:v libwebp -quality 95 -compression_level 6 -pix_fmt "
                            + (m.Alpha ? "yuva420p" : "yuv420p")
                    );
                case "avif":
                    string still1 = "-frames:v 1 -c:v libaom-av1 -still-picture 1 -crf 14 -b:v 0 -cpu-used 4 -row-mt 1";
                    return One(
                        m.Alpha
                            ? "-filter_complex \"[0:v]format=yuva444p,split[a][b];[a]format=yuv444p[c];[b]alphaextract[d]\" -map [c] -map [d] "
                                + still1
                            : "-map 0:V:0 " + still1 + " -pix_fmt yuv444p"
                    );
                case "ico":
                    Func<int, string> px = n =>
                        "scale="
                        + n
                        + ":"
                        + n
                        + ":force_original_aspect_ratio=decrease:flags=lanczos,format=rgba,pad="
                        + n
                        + ":"
                        + n
                        + ":(ow-iw)/2:(oh-ih)/2:color=0x00000000";
                    var sizes = new[] { 256, 64, 48, 32, 16 };
                    return One(
                        "-filter_complex \"[0:v]split=5"
                            + string.Concat(sizes.Select(n => "[i" + n + "]"))
                            + ";"
                            + string.Join(";", sizes.Select(n => "[i" + n + "]" + px(n) + "[o" + n + "]"))
                            + "\" "
                            + string.Join(" ", sizes.Select(n => "-map [o" + n + "]"))
                            + " -frames:v 1 -c:v png"
                    );
            }
            throw new NotSupportedException("Formato sem conversão: " + format);
        }

        static string[] One(string pass)
        {
            return new[] { pass };
        }

        static bool Has(string v, params string[] list)
        {
            return list.Contains(v);
        }

        static string Picture(MediaInfo m, bool copy)
        {
            return "-map 0:V:0 -map 0:a? " + (copy ? "-c:v copy" : "-vf " + Even + " -c:v libx264 -preset medium -crf 16 -pix_fmt yuv420p");
        }

        static string Sound(MediaInfo m, string[] keep, string make)
        {
            return m.Audio == "" ? ""
                : keep.Contains(m.Audio) ? " -c:a copy"
                : " -c:a " + make;
        }

        // A capa do álbum acompanha os formatos que a aceitam.
        static string Tune(MediaInfo m, bool cover)
        {
            if (m.Audio == "")
                throw new InvalidOperationException("Este arquivo não tem áudio.");
            return "-map 0:a:0 -map_metadata 0 " + (cover && m.Cover ? "-map 0:v:0 -c:v copy -disposition:v:0 attached_pic " : "-vn ");
        }
    }
}
