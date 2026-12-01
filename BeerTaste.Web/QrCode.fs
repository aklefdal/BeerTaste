/// Server-side QR codes, so taster tokens are never sent to a third-party service or client library.
module BeerTaste.Web.QrCode

open QRCoder

/// Renders the text (typically an absolute URL) as an inline SVG string.
let svg (text: string) : string =
    use generator = new QRCodeGenerator()
    use data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M)
    use qrCode = new SvgQRCode(data)
    qrCode.GetGraphic(6)
