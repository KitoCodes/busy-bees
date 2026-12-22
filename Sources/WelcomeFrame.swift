import SwiftUI

/// The part of the welcome that stays the same on every page: the dots, and Back, Skip and Continue.
struct WelcomeFrame<Page: View>: View {
    @Binding var step: Int
    var count: Int
    /// False while the page has a more important button of its own.
    var continueIsMain = true
    var lastButton: String
    var finish: @MainActor () -> Void
    @ViewBuilder var page: Page

    private var isLast: Bool { step == count - 1 }

    var body: some View {
        VStack(spacing: 0) {
            page
                .id(step)
                .transition(.asymmetric(insertion: .opacity, removal: .identity)) // two pages at once are unreadable
                .frame(maxWidth: .infinity, minHeight: 372, alignment: .top)
            HStack(spacing: 14) {
                if step > 0 { Button("Back") { move(-1) } }
                Spacer()
                if !isLast {
                    Button("Skip", action: finish).buttonStyle(.plain).foregroundStyle(.secondary)
                        .keyboardShortcut(.cancelAction)
                }
                Button(isLast ? lastButton : "Continue") { if isLast { finish() } else { move(1) } }
                    .keyboardShortcut(continueIsMain ? .defaultAction : nil)
            }
            .frame(minHeight: 30)
            .controlSize(.large)
            .overlay { dots }
            .padding(.top, 20)
        }
        .padding(24)
        .frame(width: 460)
    }

    private func move(_ by: Int) { withAnimation(.easeOut(duration: 0.15)) { step += by } }

    private var dots: some View {
        HStack(spacing: 7) {
            ForEach(0..<count, id: \.self) { index in
                Circle().fill(index == step ? AnyShapeStyle(.primary) : AnyShapeStyle(.quaternary)).frame(width: 7, height: 7)
            }
        }
        .accessibilityElement()
        .accessibilityLabel("Step \(step + 1) of \(count)")
    }
}

/// The headline of a page and the sentence under it.
struct WelcomeTitle: View {
    var title: String
    var text: String

    var body: some View {
        VStack(spacing: 6) {
            Text(title).font(.title.weight(.bold)).accessibilityAddTraits(.isHeader)
            Text(text).font(.title3).foregroundStyle(.secondary)
        }
        .multilineTextAlignment(.center)
        .fixedSize(horizontal: false, vertical: true)
    }
}

/// A picture with a line of text and a quieter one under it.
struct WelcomeRow<Picture: View>: View {
    var title: String
    var text: String
    @ViewBuilder var picture: Picture

    var body: some View {
        HStack(spacing: 14) {
            picture.frame(width: 52).accessibilityHidden(true)
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.body.weight(.semibold))
                Text(text).foregroundStyle(.secondary)
            }
            .fixedSize(horizontal: false, vertical: true)
            Spacer(minLength: 0)
        }
        .accessibilityElement(children: .combine)
    }
}

extension View {
    /// The soft box around a group of rows.
    func welcomeCard() -> some View {
        padding(14).background(.quaternary.opacity(0.5), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
    }
}
