// The picture behind the icons in the download's window. Tools/disk-image.applescript puts the icons on it.
import SwiftUI

struct DiskImageView: View {
    var body: some View {
        ZStack {
            LinearGradient(colors: [Color(red: 0.80, green: 0.93, blue: 1.0), Color(red: 0.53, green: 0.78, blue: 0.97)],
                           startPoint: .top, endPoint: .bottom)
            VStack(spacing: 6) {
                Text("Drag the bee into Applications").font(.system(size: 26, weight: .bold, design: .rounded))
                Text("Then open Busy Bees from there.").font(.system(size: 15, weight: .medium, design: .rounded))
            }
            .foregroundStyle(BeeView.ink)
            .position(x: 300, y: 62)
            // The bee's flight path to the folder.
            Path { path in
                path.move(to: CGPoint(x: 238, y: 218))
                path.addQuadCurve(to: CGPoint(x: 352, y: 214), control: CGPoint(x: 295, y: 168))
            }
            .stroke(BeeView.ink, style: StrokeStyle(lineWidth: 4, lineCap: .round, dash: [1, 10]))
            Image(systemName: "arrowtriangle.right.fill")
                .font(.system(size: 17)).foregroundStyle(BeeView.ink)
                .rotationEffect(.degrees(38)).position(x: 361, y: 221)
            FirstOpenNote().foregroundStyle(BeeView.ink).position(x: 300, y: 382)
        }
        .frame(width: 600, height: 440)
    }
}
