using System;

namespace WIPMonitor.Models.Enums;

/// <summary>
/// Loại công đoạn của một trạm (Station).
/// Quyết định hành vi khi trạm nhận được tín hiệu scan từ PLC:
///   - Door      : vệ sinh cánh    -> +1 tồn cánh (theo model tra từ DoorMaster)
///   - Cabinet   : vệ sinh cabinet -> +1 tồn cabinet (model = 12 ký tự đầu, bắt đầu "NR")
///   - Assembly  : lắp ráp         -> -1 (đánh dấu serial đã lắp ráp)
/// </summary>
public enum StationType
{
    Door = 0,
    Cabinet = 1,
    Assembly = 2
}
