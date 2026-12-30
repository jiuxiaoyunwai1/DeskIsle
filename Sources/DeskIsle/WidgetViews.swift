import SwiftUI
import UniformTypeIdentifiers

extension Color {
    static let isle = Color(hex: 0x416df6)
    init(hex: Int) {
        self.init(red: Double(hex >> 16) / 255, green: Double((hex >> 8) & 255) / 255, blue: Double(hex & 255) / 255)
    }
}

extension Palette {
    var colors: [Color] {
        let pair: (Int, Int)
        switch self {
        case .frost: pair = (0xffffff, 0xe4edf8)
        case .ink: pair = (0x394358, 0x151924)
        case .blue: pair = (0xdaf5ff, 0x90c4ff)
        case .mint: pair = (0xdffdee, 0x96e1d0)
        case .lilac: pair = (0xf4eaff, 0xc9b2ff)
        case .rose: pair = (0xffeee0, 0xffb4c0)
        }
        return [Color(hex: pair.0), Color(hex: pair.1)]
    }

    var gradient: LinearGradient {
        LinearGradient(colors: colors, startPoint: .topLeading, endPoint: .bottomTrailing)
    }
    var foreground: Color { self == .ink ? .white : Color(hex: 0x15203a) }
    var accent: Color {
        switch self {
        case .frost: return .isle
        case .ink: return Color(hex: 0xacc5ff)
        case .blue: return Color(hex: 0x1953a9)
        case .mint: return Color(hex: 0x147769)
        case .lilac: return Color(hex: 0x7041bf)
        case .rose: return Color(hex: 0xaa385a)
        }
    }
}

struct WidgetIconGlyph: View {
    @ObservedObject var store: WidgetStore
    let item: WidgetItem
    var size: CGFloat = 14
    var tint: Color

    var body: some View {
        switch item.icon {
        case .symbol(let name):
            Image(systemName: name)
                .font(.system(size: size, weight: .semibold))
                .foregroundStyle(tint)
        case .emoji(let text):
            Text(text)
                .font(.system(size: size + 1))
                .minimumScaleFactor(0.7)
                .lineLimit(1)
        case .image(let name):
            if let image = store.iconImage(named: name) {
                let side = size + 3
                Image(nsImage: image)
                    .resizable()
                    .interpolation(.high)
                    .scaledToFill()
                    .frame(width: side, height: side)
                    .clipShape(RoundedRectangle(cornerRadius: side * 0.24, style: .continuous))
            } else {
                Image(systemName: item.kind.symbol)
                    .font(.system(size: size, weight: .semibold))
                    .foregroundStyle(tint)
            }
        case nil:
            Image(systemName: item.kind.symbol)
                .font(.system(size: size, weight: .semibold))
                .foregroundStyle(tint)
        }
    }
}

struct AppIcon: View {
    var app: AppShortcut
    var side: CGFloat

    var body: some View {
        Image(nsImage: app.icon).resizable().interpolation(.high).scaledToFit()
            .frame(width: side, height: side).accessibilityHidden(true)
    }
}

private struct AppTile: View {
    let app: AppShortcut
    var side: CGFloat
    var showsLabels: Bool
    var launch: () -> Void
    @State private var hovered = false

    var body: some View {
        Button(action: launch) {
            VStack(spacing: 0) {
                AppIcon(app: app, side: side).scaleEffect(hovered ? 1.07 : 1)
                if showsLabels {
                    Text(app.name).lineLimit(1).truncationMode(.tail)
                        .font(.system(size: 11.5, weight: .medium)).padding(.horizontal, 3)
                }
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity)
            .background(.white.opacity(hovered ? 0.24 : 0), in: RoundedRectangle(cornerRadius: 12))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain).help("打开\(app.name)").accessibilityLabel(app.name)
        .onHover { hovered = $0 }.animation(.easeOut(duration: 0.13), value: hovered)
    }
}

struct WidgetFace: View {
    @ObservedObject var store: WidgetStore
    let item: WidgetItem
    var desktop = false
    var expand: (() -> Void)?
    @State private var page = 0
    @State private var targeted = false
    @State private var showingApps = false

    var body: some View {
        let shape = RoundedRectangle(cornerRadius: 24, style: .continuous)
        VStack(spacing: 0) {
            header.padding(.horizontal, 15).padding(.top, 8)
            if item.kind == .clock {
                ClockFace(item: item)
            } else if item.apps.isEmpty {
                Button(action: addApps) {
                    VStack(spacing: 7) {
                        Image(systemName: "plus.circle.fill").font(.system(size: 30))
                        Text("添加应用").font(.system(size: 13, weight: .medium))
                    }.frame(maxWidth: .infinity, maxHeight: .infinity).contentShape(Rectangle())
                }
                .buttonStyle(.plain).foregroundStyle(item.palette.accent).padding(.bottom, 16)
            } else if item.size == .small {
                smallFolder
            } else {
                appGrid
            }
        }
        .frame(width: item.size.dimensions.width, height: item.size.dimensions.height)
        .foregroundStyle(item.palette.foreground)
        .background {
            if desktop { shape.fill(.ultraThinMaterial) }
            shape.fill(item.palette.gradient).opacity(desktop ? 0.78 : 0.88)
        }
        .overlay { shape.strokeBorder(.white.opacity(item.palette == .ink ? 0.2 : 0.58), lineWidth: 1) }
        .overlay { if targeted { shape.strokeBorder(Color.isle, lineWidth: 3) } }
        .contentShape(shape)
        .onDrop(of: item.kind == .folder ? [.fileURL] : [], isTargeted: $targeted) { providers in
            guard item.kind == .folder else { return false }
            return acceptApplications(providers) { apps in store.update(item.id) { $0.add(apps) } }
        }
        .onChange(of: item.size) { page = 0 }
        .onChange(of: item.pageCount) { page = min(page, item.pageCount - 1) }
        .popover(isPresented: $showingApps) {
            FolderContents(store: store, id: item.id) { showingApps = false }
        }
        .contextMenu { actions }
    }

    private var header: some View {
        HStack(spacing: 6) {
            HStack(spacing: 6) {
                WidgetIconGlyph(store: store, item: item, size: 13, tint: item.palette.accent)
                Text(item.title).lineLimit(1)
            }
            .font(.system(size: 13, weight: .semibold))
            .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .leading)
            .contentShape(Rectangle())
            .overlay {
                if desktop {
                    DragSurface(locked: store.library.locked, action: openFolder)
                } else if item.kind == .folder {
                    Color.clear.contentShape(Rectangle()).onTapGesture(perform: openFolder)
                }
            }
            .help(desktop && !store.library.locked ? "拖动标题移动组件" : item.title)
            if item.kind == .folder && item.size != .small && item.pageCount > 1 {
                pageButton("chevron.left", "上一页", -1)
                Text("\(page + 1) / \(item.pageCount)").font(.system(size: 11, weight: .semibold)).monospacedDigit()
                pageButton("chevron.right", "下一页", 1)
            }
            Menu { actions } label: {
                Image(systemName: "ellipsis").font(.system(size: 14, weight: .bold))
                    .frame(width: 21, height: 21).contentShape(Rectangle())
            }
            .menuStyle(.borderlessButton).menuIndicator(.hidden).fixedSize()
            .foregroundStyle(item.palette.foreground.opacity(0.75)).help("组件选项")
        }.frame(height: 23)
    }

    private func pageButton(_ icon: String, _ label: String, _ delta: Int) -> some View {
        Button {
            page = (page + delta + item.pageCount) % item.pageCount
        } label: {
            Image(systemName: icon).font(.system(size: 11, weight: .bold)).frame(width: 21, height: 21)
                .background(item.palette.foreground.opacity(0.08), in: Circle())
        }.buttonStyle(.plain).help(label).accessibilityLabel(label)
    }

    private var smallFolder: some View {
        let cells = Array(item.apps.prefix(9))
        return Button(action: openFolder) {
            LazyVGrid(columns: Array(repeating: GridItem(.fixed(46)), count: 3), spacing: 0) {
                ForEach(cells) { app in
                    if app.id == cells.last?.id && item.apps.count > 9 {
                        Text("+\(item.apps.count - 8)").font(.system(size: 13, weight: .semibold))
                            .frame(width: 36, height: 36).background(.white.opacity(0.36), in: RoundedRectangle(cornerRadius: 10))
                            .frame(width: 43, height: 43)
                    } else { AppIcon(app: app, side: 43) }
                }
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity).contentShape(Rectangle())
        }.buttonStyle(.plain).padding(.bottom, 9).help("展开\(item.title)")
    }

    private var appGrid: some View {
        let apps = Array(item.page(page))
        let rows = item.size.capacity / 4
        let iconSide: CGFloat = (item.size == .large ? 56 : 48) + (item.showsLabels ? 0 : 6)
        return Grid(horizontalSpacing: 0, verticalSpacing: 0) {
            ForEach(0..<rows, id: \.self) { row in
                GridRow {
                    ForEach(0..<4, id: \.self) { column in
                        let index = row * 4 + column
                        if index < apps.count {
                            let app = apps[index]
                            AppTile(app: app, side: iconSide, showsLabels: item.showsLabels) { app.launch() }
                                .contextMenu {
                                    Button("打开\(app.name)") { app.launch() }
                                    Button("在访达中显示") { if let url = app.resolved { NSWorkspace.shared.activateFileViewerSelecting([url]) } }
                                    Divider()
                                    Button("从文件夹移除", role: .destructive) { store.update(item.id) { $0.apps.removeAll { $0.id == app.id } } }
                                }
                        } else {
                            Color.clear
                        }
                    }
                }
            }
        }.padding(.horizontal, 10).padding(.bottom, 9)
    }

    @ViewBuilder private var actions: some View {
        if item.kind == .folder {
            Button("添加应用…", action: addApps)
            if !item.apps.isEmpty { Button("展开文件夹", action: openFolder) }
        }
        if desktop { Button("编辑组件…") { store.manage?(item.id, false) } }
        Menu("尺寸") {
            Picker("尺寸", selection: store.binding(item, \.size)) {
                ForEach(WidgetSize.allCases, id: \.self) { Text($0.name).tag($0) }
            }.pickerStyle(.inline).labelsHidden()
        }
        Divider()
        Button(store.library.locked ? "解锁所有组件位置" : "锁定所有组件位置") { store.toggleLock() }
        Button(item.visible ? "从桌面隐藏" : "显示在桌面") { store.update(item.id) { $0.visible.toggle() } }
    }

    private func openFolder() {
        guard item.kind == .folder else { return }
        if item.apps.isEmpty { addApps() }
        else if let expand { expand() }
        else { showingApps = true }
    }

    private func addApps() { store.manage?(item.id, true) }
}

struct FolderContents: View {
    @ObservedObject var store: WidgetStore
    let id: UUID
    let close: () -> Void

    var body: some View {
        if let item = store.item(id) {
            VStack(spacing: 12) {
                HStack(spacing: 7) {
                    WidgetIconGlyph(store: store, item: item, size: 15, tint: item.palette == .ink ? Color.isle : item.palette.accent)
                    Text(item.title).font(.system(size: 16, weight: .semibold)).lineLimit(1)
                    Spacer()
                    Button { close(); store.manage?(id, true) } label: { Image(systemName: "plus") }.help("添加应用")
                    Button(action: close) { Image(systemName: "xmark.circle.fill") }.help("收起").keyboardShortcut(.cancelAction)
                }.buttonStyle(.plain).padding(.horizontal, 7)
                ScrollView {
                    LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 0), count: 4), spacing: 0) {
                        ForEach(item.apps) { app in
                            AppTile(app: app, side: 52, showsLabels: true) {
                                close()
                                app.launch()
                            }.frame(height: 80)
                        }
                    }
                }.frame(height: CGFloat(min(5, (item.apps.count + 3) / 4)) * 80)
            }.padding(14).frame(width: 400)
        }
    }
}
