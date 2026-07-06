using System;

namespace AddinHDNBeam_148464_64TH1.Models
{
    public class BeamRebarResult
    {
        public double Position { get; set; }

        public double Moment { get; set; }

        public double MomentKNm
        {
            get { return Moment / 1000000.0; }
        }

        public string SectionType { get; set; } = "";

        public string NeutralAxis { get; set; } = "";

        public double A { get; set; }

        public double AlphaM { get; set; }

        public double Zeta { get; set; }

        public double AsRequired { get; set; }

        public string MainBar { get; set; } = "";

        public string ExtraBar { get; set; } = "";

        public double SelectedArea { get; set; }

        public string Check { get; set; } = "";
    }

    public static class BeamRebarCalculator
    {
        public static BeamRebarResult Calculate(
            double position,
            double moment,
            double b,
            double h,
            double a,
            double bf,
            double hf,
            double rb,
            double rs)
        {
            double h0 = h - a;
            double mf = rb * bf * hf * (h0 - 0.5 * hf);

            if (moment > 0 && moment < mf)
            {
                return CalculateTSection(position, moment, b, h, a, bf, hf, rb, rs);
            }

            return CalculateRectSection(position, moment, b, h, a, rb, rs);
        }

        private static BeamRebarResult CalculateRectSection(
            double position,
            double moment,
            double b,
            double h,
            double a,
            double rb,
            double rs)
        {
            double h0 = h - a;
            double alphaM = Math.Abs(moment) / (rb * b * h0 * h0);
            double zeta = (1 + Math.Sqrt(1 - 2 * alphaM)) / 2;
            double asRequired = Math.Abs(moment) / (rs * zeta * h0);

            return new BeamRebarResult
            {
                Position = position,
                Moment = moment,
                SectionType = "Tiết diện chữ nhật",
                NeutralAxis = "",
                A = a,
                AlphaM = alphaM,
                Zeta = zeta,
                AsRequired = asRequired,
                Check = "Chưa chọn"
            };
        }

        private static BeamRebarResult CalculateTSection(
            double position,
            double moment,
            double b,
            double h,
            double a,
            double bf,
            double hf,
            double rb,
            double rs)
        {
            double h0 = h - a;

            double alphaM =
                (Math.Abs(moment) - rb * (bf - b) * hf * (h0 - 0.5 * hf))
                / (rb * b * h0 * h0);

            double zeta = 0.5 * (1 + Math.Sqrt(1 - 2 * alphaM));

            double asRequired =
                rb / rs * (zeta * b * h0 + (bf - b) * hf);

            return new BeamRebarResult
            {
                Position = position,
                Moment = moment,
                SectionType = "Tiết diện chữ T",
                NeutralAxis = "Đi qua cánh",
                A = a,
                AlphaM = alphaM,
                Zeta = zeta,
                AsRequired = asRequired,
                Check = "Chưa chọn"
            };
        }
    }
}