using System.Text;
using ElsewedyQRCodeApp.Models;
using QRCoder;

namespace ElsewedyQRCodeApp.Services
{
    public interface IQRCodeService
    {
        string GenerateVCardQRCodeBase64(ExternalEmployee employee);
    }

    public class QRCodeService : IQRCodeService
    {
        public string GenerateVCardQRCodeBase64(ExternalEmployee employee)
        {
            string vCardPayload = BuildVCard30(employee);

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(vCardPayload, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            
            byte[] qrCodeBytes = qrCode.GetGraphic(20);
            return $"data:image/png;base64,{Convert.ToBase64String(qrCodeBytes)}";
        }

        private static string BuildVCard30(ExternalEmployee emp)
        {
            var sb = new StringBuilder();
            const string crlf = "\r\n";

            sb.Append("BEGIN:VCARD").Append(crlf);
            sb.Append("VERSION:3.0").Append(crlf);

            // Name
            string middle = string.IsNullOrWhiteSpace(emp.MiddleName) ? "" : emp.MiddleName.Trim();
            sb.Append($"N:{emp.LastName.Trim()};{emp.FirstName.Trim()};{middle};;").Append(crlf);
            sb.Append($"FN:{emp.FirstName.Trim()} {middle} {emp.LastName.Trim()}".Replace("  ", " ").Trim()).Append(crlf);

            // Organization & Job
            sb.Append("ORG:Elsewedy Electric").Append(crlf);
            sb.Append($"TITLE:{emp.JobTitle.Trim()}").Append(crlf);
            sb.Append($"EMAIL;TYPE=WORK,INTERNET:{emp.Email.Trim()}").Append(crlf);

            // Obligatory Phone Numbers
            foreach (var phone in emp.PhoneNumbers.Where(p => !string.IsNullOrWhiteSpace(p.PhoneNumber)))
            {
                string type = phone.Label.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase) ? "CELL,MSG" : "CELL,VOICE";
                sb.Append($"TEL;TYPE={type}:{phone.PhoneNumber.Trim()}").Append(crlf);
            }

            // Optional Professional Links (Fax, Tel, LinkedIn, etc.)
            var notes = new List<string> { "Elsewedy Electric - External Employee" };
            foreach (var link in emp.ContactLinks.Where(l => !string.IsNullOrWhiteSpace(l.UrlOrValue)))
            {
                string platform = link.Platform.Trim().ToUpperInvariant();
                if (platform == "FAX")
                {
                    sb.Append($"TEL;TYPE=WORK,FAX:{link.UrlOrValue.Trim()}").Append(crlf);
                }
                else if (platform.Contains("TEL") || platform.Contains("PHONE"))
                {
                    sb.Append($"TEL;TYPE=WORK,VOICE:{link.UrlOrValue.Trim()}").Append(crlf);
                }
                else
                {
                    sb.Append($"URL;TYPE=WORK:{link.UrlOrValue.Trim()}").Append(crlf);
                    notes.Add($"{link.Platform}: {link.UrlOrValue.Trim()}");
                }
            }

            // Address & Notes
            sb.Append($"ADR;TYPE=WORK:;;{emp.CompanyAddress.Trim()};;;;{emp.WorkCountry.Trim()}").Append(crlf);
            sb.Append($"NOTE:{string.Join("\\n", notes)}").Append(crlf);
            sb.Append("END:VCARD");

            return sb.ToString();
        }
    }
}