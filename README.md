# Dragon Bridge 3D Studio

Đồ án C# Windows Forms tự dựng mô hình Cầu Rồng bằng lưới tam giác và software renderer.

## Chạy dự án
1. Mở `DragonBridge3D_Studio.sln` bằng Visual Studio 2022.
2. Cài workload **.NET desktop development** nếu Visual Studio yêu cầu.
3. Chọn **Build > Rebuild Solution**.
4. Nhấn F5.

## Chức năng chính
- Mô hình đầu rồng theo profile, thân B-spline 5 nhịp, 37 cụm vảy, đuôi hoa sen.
- Wireframe, Solid, Solid+Edges, Face Normals, Depth View.
- None, Painter, Back-face, Z-buffer, Back-face+Z-buffer.
- Camera xoay, zoom và bốn preset.
- Cờ Việt Nam và huy hiệu Đà Nẵng cách điệu.
- Phun lửa 2 lượt x 9 lần; phun nước 3 đợt.
- Thống kê số đỉnh, tam giác, mặt bị loại, FPS.

## Phím tắt
- F: lửa; W: nước; Space: toàn bộ; Esc: dừng.
- H: đổi thuật toán khử khuất; M: đổi chế độ bề mặt.
- R: đặt lại camera; mũi tên: xoay.

## Gợi ý trình diễn
Mở ở SolidEdges + BackFaceZBuffer, chọn Hero 3/4. Sau đó chuyển Wireframe, FaceNormals và Depth để giải thích thuật toán rồi trở lại Hero để chạy hoạt cảnh.
