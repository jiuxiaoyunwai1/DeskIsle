import SwiftUI
import UniformTypeIdentifiers

struct ManagerView: View {
    @ObservedObject var store: WidgetStore
    @State private var renaming = false
    @State private var deleting = false
    @State private var draft = ""
    @State private var target: WidgetItem?

    var body: some View {
        HStack(spacing: 0) {
            sidebar.frame(width: 206)
            Divider()
            if let item = store.selected {
                VStack(spacing: 0) {
                    heading(item).padding(.horizontal, 28).frame(height: 79)
                    ScrollView {
                        VStack(alignment: .leading, spacing: 0) {
                            scene(item)
                            appearance(item).frame(height: 72)
                            Divider()
                            if item.kind == .folder { FolderEditor(store: store, item: item) }
                            else { clockSettings(item) }
                        }.padding(.horizontal, 28).padding(.bottom, 24)
                    }
                    .id(item.id)
                    if let error = store.saveError {
                        Text(error).font(.caption).foregroundStyle(.red).padding(6)
                    }
                }.frame(maxWidth: .infinity, maxHeight: .infinity)
            } else {
                VStack(spacing: 16) {
                    Image(systemName: "square.grid.2x2").font(.system(size: 44)).foregroundStyle(.secondary)
                    Text("还没有桌面组件").font(.title2.weight(.semibold))
                    Button("创建桌面文件夹") { store.create(.folder) }.buttonStyle(.borderedProminent).controlSize(.large)
                }.frame(maxWidth: .infinity, maxHeight: .infinity)
            }
        }
        .frame(minWidth: 840, minHeight: 560)
        .background(Color(nsColor: .controlBackgroundColor)).tint(.isle).ignoresSafeArea()
        .sheet(item: $store.picker) { target in
            if let folder = store.item(target.id) {
                AppPicker(folder: folder) { apps in store.update(target.id) { $0.add(apps) } }
            }
        }
        .alert("重命名组件", isPresented: $renaming) {
            TextField("名称", text: $draft)
            Button("取消", role: .cancel) {}
            Button("保存") {
                guard let target else { return }
                let name = draft.trimmingCharacters(in: .whitespacesAndNewlines)
                if !name.isEmpty { store.update(target.id) { $0.title = String(name.prefix(40)) } }
            }
        }
        .alert("删除“\(target?.title ?? "")”？", isPresented: $deleting) {
            Button("取消", role: .cancel) {}
            Button("删除", role: .destructive) { if let target { store.remove(target.id) } }
        } message: { Text("只会删除这个小组件，Mac 上的应用会保留。") }
    }

    private var sidebar: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack(spacing: 7) {
                Image(nsImage: NSApp.applicationIconImage).resizable().frame(width: 44, height: 44)
                Text("桌屿").font(.system(size: 21, weight: .bold))
            }.padding(.top, 41).padding(.bottom, 22).padding(.leading, 2)
            Menu {
                ForEach(WidgetKind.allCases, id: \.self) { kind in
                    Button { store.create(kind) } label: { Label(kind.name, systemImage: kind.symbol) }
                }
            } label: {
                Label("添加小组件", systemImage: "plus").font(.system(size: 13, weight: .semibold))
                    .labelStyle(.titleAndIcon).foregroundStyle(.white)
                    .frame(maxWidth: .infinity).frame(height: 35)
                    .background(Color.isle.gradient, in: RoundedRectangle(cornerRadius: 9))
                    .contentShape(Rectangle())
            }.menuStyle(.button).buttonStyle(.plain).menuIndicator(.hidden)
            Text("我的组件").font(.system(size: 12, weight: .medium)).foregroundStyle(.secondary)
                .padding(.top, 28).padding(.leading, 9).padding(.bottom, 9)
            ScrollViewReader { scroller in
                ScrollView {
                    VStack(spacing: 5) {
                        ForEach(store.library.widgets) { item in
                            let selected = store.selectedID == item.id
                            Button { store.selectedID = item.id } label: {
                                HStack(spacing: 9) {
                                    Image(systemName: item.kind.symbol).font(.system(size: 15))
                                        .foregroundStyle(selected ? Color.isle : Color.secondary).frame(width: 20)
                                    Text(item.title).font(.system(size: 13, weight: selected ? .semibold : .regular)).lineLimit(1)
                                    Spacer(minLength: 1)
                                    if !item.visible { Image(systemName: "eye.slash").font(.caption).foregroundStyle(.secondary) }
                                }
                                .padding(.horizontal, 10).frame(height: 36)
                                .background(selected ? Color.isle.opacity(0.13) : .clear, in: RoundedRectangle(cornerRadius: 8))
                                .contentShape(Rectangle())
                            }.buttonStyle(.plain).help(item.title).id(item.id)
                                .contextMenu { itemMenu(item) }
                        }
                    }
                }.onChange(of: store.selectedID) { if let id = store.selectedID { scroller.scrollTo(id) } }
            }
            Divider().padding(.bottom, 17)
            HStack {
                Image(systemName: store.library.locked ? "lock.fill" : "lock.open").frame(width: 18)
                Text("锁定位置").font(.system(size: 13))
                Spacer()
                Toggle("锁定所有组件位置", isOn: Binding(get: { store.library.locked }, set: { _ in store.toggleLock() }))
                    .labelsHidden().toggleStyle(.switch).controlSize(.small)
            }.padding(.horizontal, 7).padding(.bottom, 23).help("锁定后，所有桌面组件都无法被拖动")
        }.padding(.horizontal, 15).background(Color(nsColor: .windowBackgroundColor))
    }

    private func heading(_ item: WidgetItem) -> some View {
        HStack(spacing: 10) {
            Button { rename(item) } label: {
                HStack(spacing: 9) {
                    Text(item.title).font(.system(size: 23, weight: .bold)).lineLimit(1)
                    Image(systemName: "pencil").font(.system(size: 15, weight: .medium)).foregroundStyle(.secondary)
                }
            }.buttonStyle(.plain).help("重命名组件")
            Spacer(minLength: 10)
            Toggle("显示在桌面", isOn: store.binding(item, \.visible)).toggleStyle(.switch).fixedSize()
            Menu { itemMenu(item) } label: {
                Image(systemName: "ellipsis.circle").font(.system(size: 18))
            }.menuIndicator(.hidden).menuStyle(.borderlessButton).fixedSize().help("更多操作")
        }.padding(.top, 8)
    }

    @ViewBuilder private func itemMenu(_ item: WidgetItem) -> some View {
        Button("重命名…") { rename(item) }
        Button("重置桌面位置") { store.update(item.id) { $0.placement = nil; $0.visible = true } }
        Divider()
        Button("删除组件…", role: .destructive) { target = item; deleting = true }
    }

    private func rename(_ item: WidgetItem) {
        target = item
        draft = item.title
        renaming = true
    }

    private func scene(_ item: WidgetItem) -> some View {
        Color.clear.frame(maxWidth: .infinity).frame(height: item.size.dimensions.height + 66)
            .background {
                if let image = NSImage(named: "Lake") {
                    Image(nsImage: image).resizable().scaledToFill()
                } else {
                    LinearGradient(colors: [Color(hex: 0x79a4ec), Color(hex: 0xfed2c5), Color(hex: 0x415593)],
                                   startPoint: .top, endPoint: .bottom)
                }
            }
            .overlay {
                WidgetFace(store: store, item: item)
                    .shadow(color: .black.opacity(0.18), radius: 13, y: 7)
                    .shadow(color: .black.opacity(0.06), radius: 2, y: 1)
            }
            .clipShape(RoundedRectangle(cornerRadius: 17, style: .continuous))
    }

    private func appearance(_ item: WidgetItem) -> some View {
        HStack(spacing: 12) {
            Text("尺寸").fontWeight(.medium)
            Picker("尺寸", selection: store.binding(item, \.size)) {
                ForEach(WidgetSize.allCases, id: \.self) { size in Text(size.name).tag(size) }
            }.labelsHidden().pickerStyle(.segmented).frame(width: 159)
            Spacer()
            Text("配色").fontWeight(.medium)
            HStack(spacing: 7) {
                ForEach(Palette.allCases, id: \.self) { palette in
                    Button { store.update(item.id) { $0.palette = palette } } label: {
                        Circle().fill(palette.gradient).frame(width: 22, height: 22)
                            .overlay(Circle().strokeBorder(.black.opacity(0.09)))
                            .padding(3).overlay(Circle().strokeBorder(palette == item.palette ? Color.isle : .clear, lineWidth: 2))
                            .contentShape(Circle())
                    }.buttonStyle(.plain).help(palette.name).accessibilityLabel(palette.name)
                }
            }
        }
    }

    private func clockSettings(_ item: WidgetItem) -> some View {
        HStack {
            VStack(alignment: .leading, spacing: 7) {
                Text("本地时间").font(.system(size: 16, weight: .semibold))
                Text("跟随 Mac 的时间和时区，大号组件包含当月日历。").foregroundStyle(.secondary)
            }
            Spacer()
            Toggle("显示秒数", isOn: store.binding(item, \.showsSeconds)).toggleStyle(.switch).controlSize(.small)
        }.padding(.vertical, 22)
    }
}

private struct FolderEditor: View {
    @ObservedObject var store: WidgetStore
    let item: WidgetItem
    @State private var targeted = false

    var body: some View {
        VStack(alignment: .leading, spacing: 13) {
            HStack(spacing: 9) {
                Text("文件夹应用").font(.system(size: 16, weight: .semibold))
                Text("\(item.apps.count)").font(.system(size: 12, weight: .medium, design: .rounded))
                    .foregroundStyle(.secondary).padding(.horizontal, 7).padding(.vertical, 2)
                    .background(.secondary.opacity(0.1), in: Capsule())
                Spacer()
                if item.size != .small {
                    Toggle("显示名称", isOn: store.binding(item, \.showsLabels)).toggleStyle(.switch).controlSize(.small)
                        .padding(.trailing, 9)
                }
                Button { store.picker = PickerTarget(id: item.id) } label: {
                    Label("添加应用", systemImage: "plus").font(.system(size: 13, weight: .medium)).padding(.vertical, 2)
                }.buttonStyle(.borderedProminent)
            }
            if item.apps.isEmpty {
                Button { store.picker = PickerTarget(id: item.id) } label: {
                    Text("点击选择应用，或从访达拖入 .app 文件").foregroundStyle(.secondary)
                        .frame(maxWidth: .infinity).frame(height: 100)
                        .overlay(RoundedRectangle(cornerRadius: 12).strokeBorder(.secondary.opacity(0.4), style: StrokeStyle(dash: [5])))
                        .contentShape(Rectangle())
                }.buttonStyle(.plain)
            } else {
                LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 10), count: 4), spacing: 9) {
                    ForEach(item.apps) { app in
                        EditorCell(app: app) {
                            store.update(item.id) { $0.apps.removeAll { $0.id == app.id } }
                        } move: { id in
                            withAnimation(.easeInOut(duration: 0.17)) { store.update(item.id) { $0.move(id, to: app.id) } }
                        }
                    }
                }
                Text("拖动上方应用可调整顺序，也可从访达拖入应用。")
                    .font(.system(size: 12)).foregroundStyle(.secondary)
            }
        }
        .padding(.top, 18).padding(.bottom, 8).contentShape(Rectangle())
        .overlay { if targeted { RoundedRectangle(cornerRadius: 12).strokeBorder(Color.isle, lineWidth: 2) } }
        .onDrop(of: [.fileURL], isTargeted: $targeted) { providers in
            acceptApplications(providers) { apps in store.update(item.id) { $0.add(apps) } }
        }
    }
}

private struct EditorCell: View {
    let app: AppShortcut
    let remove: () -> Void
    let move: (String) -> Void
    @State private var hovered = false
    @State private var targeted = false

    var body: some View {
        HStack(spacing: 6) {
            AppIcon(app: app, side: 32)
            Text(app.name).lineLimit(1).font(.system(size: 12.5))
            Spacer(minLength: 0)
            Button(action: remove) {
                Image(systemName: "xmark.circle.fill").foregroundStyle(.secondary)
            }.buttonStyle(.plain).opacity(hovered ? 1 : 0.42).help("移除\(app.name)")
        }
        .padding(.leading, 7).padding(.trailing, 9).frame(height: 47)
        .background(.secondary.opacity(hovered ? 0.13 : 0.075), in: RoundedRectangle(cornerRadius: 10))
        .overlay { if targeted { RoundedRectangle(cornerRadius: 10).strokeBorder(Color.isle, lineWidth: 2) } }
        .contentShape(Rectangle()).onHover { hovered = $0 }
        .draggable(app.id)
        .dropDestination(for: String.self) { values, _ in
            guard let source = values.first else { return false }
            move(source)
            return true
        } isTargeted: { targeted = $0 }
    }
}
