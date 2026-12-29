import SwiftUI

struct ClockFace: View {
    let item: WidgetItem
    private var small: Bool { item.size == .small }

    var body: some View {
        TimelineView(.periodic(from: Date(timeIntervalSince1970: 0), by: item.showsSeconds ? 1 : 60)) { tick in
            let date = tick.date
            VStack(spacing: 0) {
                HStack(spacing: 22) {
                    if !small { dial(date) }
                    VStack(alignment: small ? .center : .leading, spacing: 6) {
                        Text(date, format: item.showsSeconds ? Date.FormatStyle().hour(.twoDigits(amPM: .omitted)).minute().second() : Date.FormatStyle().hour(.twoDigits(amPM: .omitted)).minute())
                            .font(.system(size: small ? 43 : 49, weight: .medium, design: .rounded))
                            .monospacedDigit().lineLimit(1).minimumScaleFactor(0.65)
                        Text(date, format: .dateTime.month().day().weekday(.wide))
                            .font(.system(size: 14, weight: .medium)).foregroundStyle(item.palette.foreground.opacity(0.72))
                    }.frame(maxWidth: .infinity, alignment: small ? .center : .leading)
                }.frame(height: 137)
                if item.size == .large {
                    Divider().opacity(0.6)
                    month(date).padding(.top, 9)
                }
            }.padding(.horizontal, small ? 9 : 23).padding(.bottom, 13)
        }.environment(\.locale, Locale(identifier: "zh_CN"))
    }

    private func dial(_ date: Date) -> some View {
        let parts = Calendar.current.dateComponents([.hour, .minute, .second], from: date)
        let minutes = Double(parts.minute ?? 0)
        return ZStack {
            Circle().fill(.white.opacity(item.palette == .ink ? 0.1 : 0.56))
            ForEach(0..<12, id: \.self) { i in
                Capsule().frame(width: 2, height: i % 3 == 0 ? 9 : 5).opacity(0.65)
                    .offset(y: -46).rotationEffect(.degrees(Double(i * 30)))
            }
            Capsule().frame(width: 5, height: 30).offset(y: -13)
                .rotationEffect(.degrees(Double(parts.hour ?? 0) * 30 + minutes / 2))
            Capsule().frame(width: 3, height: 43).offset(y: -20).rotationEffect(.degrees(minutes * 6))
            if item.showsSeconds {
                Capsule().fill(item.palette.accent).frame(width: 1.5, height: 56).offset(y: -16)
                    .rotationEffect(.degrees(Double(parts.second ?? 0) * 6))
            }
            Circle().fill(item.palette.accent).frame(width: 8, height: 8)
        }.frame(width: 110, height: 110)
    }

    private func month(_ date: Date) -> some View {
        let calendar = Calendar(identifier: .gregorian)
        let first = calendar.dateInterval(of: .month, for: date)?.start ?? date
        let offset = (calendar.component(.weekday, from: first) + 5) % 7
        let count = calendar.range(of: .day, in: .month, for: date)?.count ?? 0
        let today = calendar.component(.day, from: date)
        let weekdays = ["一", "二", "三", "四", "五", "六", "日"]
        return LazyVGrid(columns: Array(repeating: GridItem(.flexible()), count: 7), spacing: 3) {
            ForEach(weekdays, id: \.self) { Text($0).font(.caption).opacity(0.6).frame(height: 19) }
            ForEach(0..<(count + offset), id: \.self) { i in
                let day = i + 1 - offset
                Text(day > 0 ? "\(day)" : "")
                    .font(.system(size: 12, weight: .medium, design: .rounded))
                    .foregroundStyle(day == today ? (item.palette == .ink ? Color.black : .white) : item.palette.foreground)
                    .frame(width: 24, height: 24)
                    .background(day == today ? item.palette.accent : Color.clear, in: Circle())
            }
        }.frame(maxHeight: .infinity, alignment: .top)
    }
}
