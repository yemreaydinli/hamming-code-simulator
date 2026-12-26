using System;
using System.Collections.Generic;
using System.Linq;

namespace HammingSimulatorApp
{
    public class HammingSimulator
    {
        public int CalculateParityBitsCount(int dataLength)
        {
            int k = 0;
            while ((1 << k) < dataLength + k + 1)
            {
                k++;
            }
            return k;
        }

        public bool IsPowerOfTwo(int n) => (n & (n - 1)) == 0 && n > 0;

        /// <summary>
        /// Bellek bloğundaki her 1-tabanlı pozisyon için rol etiketini (P1, P2, D1, P4, ..., P0) üretir.
        /// </summary>
        public List<BitCellInfo> DescribeBits(string encodedBits, bool secDed = false)
        {
            var cells = new List<BitCellInfo>();
            if (string.IsNullOrEmpty(encodedBits))
                return cells;

            int hammingLength = secDed ? encodedBits.Length - 1 : encodedBits.Length;
            int dataCounter = 1;

            for (int pos = 1; pos <= hammingLength; pos++)
            {
                bool isParity = IsPowerOfTwo(pos);
                string label = isParity ? $"P{pos}" : $"D{dataCounter++}";
                cells.Add(new BitCellInfo
                {
                    Position = pos,
                    Bit = encodedBits[pos - 1],
                    Label = label,
                    IsParity = isParity,
                    IsOverallParity = false
                });
            }

            if (secDed && encodedBits.Length > hammingLength)
            {
                cells.Add(new BitCellInfo
                {
                    Position = encodedBits.Length,
                    Bit = encodedBits[^1],
                    Label = "P0",
                    IsParity = true,
                    IsOverallParity = true
                });
            }

            return cells;
        }

        /// <summary>
        /// Verilen ikili (binary) veriyi Hamming SEC veya SEC-DED (genel parite P0 dahil) olarak kodlar.
        /// </summary>
        public string Encode(string dataBits, bool secDed = false)
        {
            if (string.IsNullOrWhiteSpace(dataBits) || dataBits.Any(c => c != '0' && c != '1'))
                throw new ArgumentException("Veri yalnızca 0 ve 1 karakterlerinden oluşmalıdır.", nameof(dataBits));

            int m = dataBits.Length;
            int k = CalculateParityBitsCount(m);
            int hammingBits = m + k;

            int[] encoded = new int[hammingBits + 1];
            int dataIndex = 0;

            for (int i = 1; i <= hammingBits; i++)
            {
                if (!IsPowerOfTwo(i))
                {
                    encoded[i] = dataBits[dataIndex] - '0';
                    dataIndex++;
                }
            }

            for (int i = 0; i < k; i++)
            {
                int parityPos = 1 << i;
                encoded[parityPos] = CalculateParity(encoded, parityPos, hammingBits);
            }

            string result = string.Join("", encoded.Skip(1));

            if (secDed)
            {
                int overallParity = 0;
                for (int i = 1; i <= hammingBits; i++)
                {
                    overallParity ^= encoded[i];
                }
                result += overallParity.ToString();
            }

            return result;
        }

        public string InjectError(string encodedData, int errorPosition)
        {
            if (errorPosition < 1 || errorPosition > encodedData.Length)
                return encodedData;

            char[] bits = encodedData.ToCharArray();
            int arrayIndex = errorPosition - 1;
            bits[arrayIndex] = bits[arrayIndex] == '0' ? '1' : '0';
            return new string(bits);
        }

        /// <summary>
        /// Bellekteki kodlanmış veriyi kontrol eder; tek bit hatasını düzeltir, SEC-DED modunda çift bit hatasını tespit eder.
        /// </summary>
        public CorrectionResult CheckAndCorrect(string receivedBits, bool secDed = false)
        {
            if (string.IsNullOrWhiteSpace(receivedBits) || receivedBits.Any(c => c != '0' && c != '1'))
                throw new ArgumentException("Alınan bit dizisi yalnızca 0 ve 1 içermelidir.", nameof(receivedBits));

            int totalLength = receivedBits.Length;
            int hammingLength = secDed ? totalLength - 1 : totalLength;

            int[] received = new int[totalLength + 1];
            for (int i = 0; i < totalLength; i++)
            {
                received[i + 1] = receivedBits[i] - '0';
            }

            int k = 0;
            while ((1 << k) <= hammingLength)
            {
                k++;
            }

            int syndrome = 0;
            for (int i = 0; i < k; i++)
            {
                int parityPos = 1 << i;
                int parityValue = CalculateParity(received, parityPos, hammingLength);
                if (parityValue != 0)
                {
                    syndrome += parityPos;
                }
            }

            string syndromeBinary = Convert.ToString(syndrome, 2).PadLeft(Math.Max(1, k), '0');

            var result = new CorrectionResult
            {
                SyndromeWord = syndrome,
                SyndromeBinary = syndromeBinary,
                ParityBitCount = k
            };

            if (!secDed)
            {
                result.HasError = syndrome != 0;
                result.ErrorPosition = syndrome;

                if (result.HasError)
                {
                    if (syndrome <= hammingLength)
                    {
                        received[syndrome] ^= 1;
                    }
                    else
                    {
                        result.IsUncorrectableError = true;
                    }
                }
            }
            else
            {
                int overallParity = 0;
                for (int i = 1; i <= totalLength; i++)
                {
                    overallParity ^= received[i];
                }

                result.OverallParityError = overallParity != 0;

                if (syndrome == 0 && overallParity == 0)
                {
                    // Hata yok
                    result.HasError = false;
                    result.ErrorPosition = 0;
                }
                else if (syndrome != 0 && overallParity == 1)
                {
                    // Standart Hamming bölgesinde tek bit hatası
                    result.HasError = true;
                    if (syndrome <= hammingLength)
                    {
                        result.ErrorPosition = syndrome;
                        received[syndrome] ^= 1;
                    }
                    else
                    {
                        result.IsUncorrectableError = true;
                    }
                }
                else if (syndrome == 0 && overallParity == 1)
                {
                    // Sadece genel parite (P0) bitinde tek bit hatası
                    result.HasError = true;
                    result.ErrorPosition = totalLength;
                    received[totalLength] ^= 1;
                }
                else
                {
                    // syndrome != 0 && overallParity == 0 -> Çift bit hatası (SEC-DED tespiti)
                    result.HasError = true;
                    result.IsDoubleError = true;
                    result.IsUncorrectableError = true;
                    result.ErrorPosition = 0;
                }
            }

            var extractedData = new char[hammingLength - k];
            int writeIdx = 0;
            for (int i = 1; i <= hammingLength; i++)
            {
                if (!IsPowerOfTwo(i) && writeIdx < extractedData.Length)
                {
                    extractedData[writeIdx++] = (char)('0' + received[i]);
                }
            }

            result.CorrectedBits = new string(extractedData, 0, writeIdx);
            result.CorrectedEncodedBits = string.Join("", received.Skip(1));
            return result;
        }

        private int CalculateParity(int[] bits, int parityPos, int totalBits)
        {
            int count = 0;
            for (int i = 1; i <= totalBits; i++)
            {
                if ((i & parityPos) == parityPos)
                {
                    count ^= bits[i];
                }
            }
            return count;
        }
    }

    public class BitCellInfo
    {
        public int Position { get; set; }
        public char Bit { get; set; }
        public string Label { get; set; } = "";
        public bool IsParity { get; set; }
        public bool IsOverallParity { get; set; }
    }

    public class CorrectionResult
    {
        public int SyndromeWord { get; set; }
        public string SyndromeBinary { get; set; } = "0";
        public int ParityBitCount { get; set; }
        public bool HasError { get; set; }
        public bool OverallParityError { get; set; }
        public bool IsDoubleError { get; set; }
        public bool IsUncorrectableError { get; set; }
        public int ErrorPosition { get; set; }
        public string? CorrectedBits { get; set; }
        public string? CorrectedEncodedBits { get; set; }
    }
}
