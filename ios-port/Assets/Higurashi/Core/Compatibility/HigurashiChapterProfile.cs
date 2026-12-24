using System;

namespace Higurashi.IOS.Compatibility
{
    public sealed class HigurashiChapterProfile
    {
        public HigurashiChapterProfile(
            int episodeNumber,
            string productName,
            string bundleIdentifier,
            string dataDirectoryName,
            string dataPackFileName,
            long expectedDataPackSize,
            string expectedDataPackSha256,
            string gameId,
            string chapterSlug,
            string chineseChapterTitle,
            long legacyDataPackSize,
            string legacyDataPackSha256)
        {
            EpisodeNumber = episodeNumber;
            EpisodeCode = episodeNumber.ToString("00");
            ProductName = productName;
            BundleIdentifier = bundleIdentifier;
            DataDirectoryName = dataDirectoryName;
            DataPackFileName = dataPackFileName;
            ExpectedDataPackSize = expectedDataPackSize;
            ExpectedDataPackSha256 = expectedDataPackSha256;
            GameId = gameId;
            ChapterSlug = chapterSlug;
            ChineseChapterTitle = chineseChapterTitle;
            LegacyDataPackSize = legacyDataPackSize;
            LegacyDataPackSha256 = legacyDataPackSha256;
        }

        public int EpisodeNumber { get; }
        public string EpisodeCode { get; }
        public string ProductName { get; }
        public string BundleIdentifier { get; }
        public string DataDirectoryName { get; }
        public string DataPackFileName { get; }
        public long ExpectedDataPackSize { get; }
        public string ExpectedDataPackSha256 { get; }
        public long LegacyDataPackSize { get; }
        public string LegacyDataPackSha256 { get; }

        public bool AcceptsDataPackSize(long bytes) =>
            bytes == ExpectedDataPackSize || bytes == LegacyDataPackSize;

        public bool MatchesDataPack(long bytes, string sha256) =>
            (bytes == ExpectedDataPackSize &&
             string.Equals(sha256, ExpectedDataPackSha256, StringComparison.OrdinalIgnoreCase)) ||
            (bytes == LegacyDataPackSize &&
             string.Equals(sha256, LegacyDataPackSha256, StringComparison.OrdinalIgnoreCase));

        public string GameId { get; }
        public string ChapterSlug { get; }
        public string ChineseChapterTitle { get; }
        public string FullChineseTitle => "寒蝉鸣泣之时 " + ChineseChapterTitle;
        public string ArtifactStem => "Higurashi-" + EpisodeCode + "-iOS-unsigned";
    }

    public static class HigurashiChapterProfiles
    {
        public static readonly HigurashiChapterProfile Episode01 = new HigurashiChapterProfile(
            1, "HigurashiEp01", "com.bugjump.higurashi.ep01", "HigurashiEp01_Data",
            "Higurashi-01-data.zip", 1921860004L,
            "A5F0E305941B0BB8546D300F524FF95403F1C095A898DE1DA5468A41A474E473",
            "higurashi-01", "onikakushi", "鬼隐篇",
            1919394073L, "82EA7368576B2EC1E313505E854C784B67D44FBD36472F70A54FD6BE480CEB4F");

        public static readonly HigurashiChapterProfile Episode02 = new HigurashiChapterProfile(
            2, "HigurashiEp02", "com.bugjump.higurashi.ep02", "HigurashiEp02_Data",
            "Higurashi-02-data.zip", 2271915815L,
            "45DF760BA8EEB3D32195539D8107DA8D148B7CFAA8C48589D3DA8A93B16E9070",
            "higurashi-02", "watanagashi", "绵流篇",
            2269419044L, "0481E9D02ED7A993BFC0CC4BEA378DC35E16621BEEBC09578057533FE0DC1CF0");

        public static readonly HigurashiChapterProfile Episode03 = new HigurashiChapterProfile(
            3, "HigurashiEp03", "com.bugjump.higurashi.ep03", "HigurashiEp03_Data",
            "Higurashi-03-data.zip", 2081451737L,
            "C06A1D1380C64B00D4E3DB8155098834051A45F302CFBE4D48EBA47A36EDECAB",
            "higurashi-03", "tatarigoroshi", "祟杀篇",
            2079546842L, "13F2957DC7D6F2A6A7A9DAE737E3C4029D30A20F4E34B200AE5499C79C3A5FEF");

        public static readonly HigurashiChapterProfile Episode04 = new HigurashiChapterProfile(
            4, "HigurashiEp04", "com.bugjump.higurashi.ep04", "HigurashiEp04_Data",
            "Higurashi-04-data.zip", 1418127972L,
            "27FD8DBDC08828F07314DE55680278348579B3A25C81720BE1E9624D5EC58EB5",
            "higurashi-04", "himatsubushi", "暇溃篇",
            1416754682L, "473DA280F2F4D98BE3B961FAD4D871D369CB71CF4DA51DCF395A2D542AC557ED");

        public static readonly HigurashiChapterProfile Episode05 = new HigurashiChapterProfile(
            5, "HigurashiEp05", "com.bugjump.higurashi.ep05", "HigurashiEp05_Data",
            "Higurashi-05-data.zip", 1963150668L,
            "4AFFA62E8542ACE6B916C5B20336B57F4EEB86845B11A1E3CA5BEC41704F8FDD",
            "higurashi-05", "meakashi", "目明篇",
            1961020275L, "AFAAD2CCBF45C9BC6729C020DE6E86A58CB741EFD889280681181B243644A302");

        public static readonly HigurashiChapterProfile Episode06 = new HigurashiChapterProfile(
            6, "HigurashiEp06", "com.bugjump.higurashi.ep06", "HigurashiEp06_Data",
            "Higurashi-06-data.zip", 2526063935L,
            "DAFABFF6FE292D4697EC40770F8BFDC42FCE9D40AD980B62DAD856000D0260BB",
            "higurashi-06", "tsumihoroboshi", "罪灭篇",
            2524592182L, "460C397D1F7B4B7FC756E3273A238DD1AC9FF2D4F89BFD417341038CD7B47869");

        public static readonly HigurashiChapterProfile Episode07 = new HigurashiChapterProfile(
            7, "HigurashiEp07", "com.bugjump.higurashi.ep07", "HigurashiEp07_Data",
            "Higurashi-07-data.zip", 2566978656L,
            "27F3388B4B7D06EF4C479ED4F1E93DC0EA3A3A260FF0FDDED238E749BC38FEDE",
            "higurashi-07", "minagoroshi", "皆杀篇",
            2565499174L, "189A0538BE429C9C66CC5F3B74D20ED2E945A50C64F2C50CCF1600121D6C8318");

        public static readonly HigurashiChapterProfile Episode08 = new HigurashiChapterProfile(
            8, "HigurashiEp08", "com.bugjump.higurashi.ep08", "HigurashiEp08_Data",
            "Higurashi-08-data.zip", 2875046400L,
            "64679830DAA4ED56480164CE6205F42E4305C38B5B9DDB695AC36A3951F8AB42",
            "higurashi-08", "matsuribayashi", "祭囃篇",
            2866026480L, "63641448EEC692688370171DDCF7A7263E3C0534B7933B75C5B565DEB4487A35");

        public static HigurashiChapterProfile ForEpisode(int episodeNumber)
        {
            switch (episodeNumber)
            {
                case 1: return Episode01;
                case 2: return Episode02;
                case 3: return Episode03;
                case 4: return Episode04;
                case 5: return Episode05;
                case 6: return Episode06;
                case 7: return Episode07;
                case 8: return Episode08;
                default:
                    throw new ArgumentOutOfRangeException(nameof(episodeNumber), episodeNumber,
                        "This episode has not been configured yet.");
            }
        }

        /// <summary>
        /// Resolves the effective iOS Bundle ID for a build request.
        /// Rejects a single custom Bundle ID when <paramref name="chapterSelection"/>
        /// is <c>all</c> so the 8-chapter matrix never emits colliding identifiers.
        /// </summary>
        public static string ResolveBuildBundleIdentifier(
            string chapterSelection,
            int episodeNumber,
            string customBundleIdentifier)
        {
            var profile = ForEpisode(episodeNumber);
            var trimmed = customBundleIdentifier == null ? string.Empty : customBundleIdentifier.Trim();
            if (string.Equals(chapterSelection, "all", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(trimmed))
                {
                    throw new ArgumentException(
                        "Cannot use a single custom bundle identifier '" + trimmed +
                        "' when building all chapters; leave bundle_identifier blank to use " +
                        "each chapter's default Bundle ID or build a single chapter.",
                        nameof(customBundleIdentifier));
                }

                return profile.BundleIdentifier;
            }

            return string.IsNullOrEmpty(trimmed) ? profile.BundleIdentifier : trimmed;
        }

        public static HigurashiChapterProfile ForProductName(string productName)
        {
            if (string.Equals(productName, Episode08.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode08;
            }
            if (string.Equals(productName, Episode07.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode07;
            }
            if (string.Equals(productName, Episode06.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode06;
            }
            if (string.Equals(productName, Episode05.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode05;
            }
            if (string.Equals(productName, Episode04.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode04;
            }
            if (string.Equals(productName, Episode03.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode03;
            }
            if (string.Equals(productName, Episode02.ProductName, StringComparison.OrdinalIgnoreCase))
            {
                return Episode02;
            }
            return Episode01;
        }
    }
}
