import Foundation
import CoreText
import CoreGraphics
let a=CommandLine.arguments
let provider=CGDataProvider(url:URL(fileURLWithPath:a[1]) as CFURL)!
let cg=CGFont(provider)!
let font=CTFontCreateWithGraphicsFont(cg,CGFloat(Double(a[2])!),nil,nil)
let str=NSAttributedString(string:a[3],attributes:[NSAttributedString.Key(kCTFontAttributeName as String):font])
let line=CTLineCreateWithAttributedString(str)
var ascent:CGFloat=0, descent:CGFloat=0, leading:CGFloat=0
let w=ceil(CTLineGetTypographicBounds(line,&ascent,&descent,&leading))+4
let h=ceil(ascent+descent)+4
var paths=""
func f(_ n:CGFloat)->String { String(format:"%.2f",Double(n)) }
for run in CTLineGetGlyphRuns(line) as! [CTRun] {
 let count=CTRunGetGlyphCount(run)
 var glyphs=[CGGlyph](repeating:0,count:count), positions=[CGPoint](repeating:.zero,count:count)
 CTRunGetGlyphs(run,CFRange(location:0,length:0),&glyphs); CTRunGetPositions(run,CFRange(location:0,length:0),&positions)
 for i in 0..<count {
  if let path=CTFontCreatePathForGlyph(font,glyphs[i],nil) {
   var d=""
   path.applyWithBlock { p in
    let e=p.pointee; let pt=e.points
    switch e.type {
    case .moveToPoint:d += "M\(f(pt[0].x)) \(f(pt[0].y))"
    case .addLineToPoint:d += "L\(f(pt[0].x)) \(f(pt[0].y))"
    case .addQuadCurveToPoint:d += "Q\(f(pt[0].x)) \(f(pt[0].y)) \(f(pt[1].x)) \(f(pt[1].y))"
    case .addCurveToPoint:d += "C\(f(pt[0].x)) \(f(pt[0].y)) \(f(pt[1].x)) \(f(pt[1].y)) \(f(pt[2].x)) \(f(pt[2].y))"
    case .closeSubpath:d += "Z"
    @unknown default:break
    }
   }
   paths += "<path transform=\"translate(\(f(positions[i].x)) \(f(positions[i].y)))\" d=\"\(d)\"/>"
  }
 }
}
print("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"\(Int(w))\" height=\"\(Int(h))\"><g fill=\"\(a[4])\" transform=\"translate(2,\(f(ascent+2))) scale(1,-1)\">\(paths)</g></svg>")
