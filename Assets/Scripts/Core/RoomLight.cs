namespace Majungbul.Core
{
    /// <summary>방의 밝기 단계. Dark = 불 꺼짐(주인공 둘레만 보인다), Dim = 다녀간 방, Lit = 전등이 켜진 방.</summary>
    public enum RoomLight { Dark, Dim, Lit }

    /// <summary>
    /// 방 조명 규칙(ADR 0015). 처음에는 아이가 있는 방만 밝아서, 어디로 가야 하는지가 화면으로 보인다.
    ///   전기가 나가면 모든 방이 Dark
    ///   아이 자리가 있는 방과 아이가 지금 있는 방은 Lit
    ///   주인공이 한 번 들어가 본 방, 그리고 둘째 밤부터는 모든 방이 Dim(이미 아는 집이다)
    ///   그 밖은 Dark
    /// </summary>
    public static class RoomLights
    {
        public static RoomLight Level(string room, string seatRoom, string childRoom, bool visited, int night, bool powerOn)
        {
            if (string.IsNullOrEmpty(room) || !powerOn) return RoomLight.Dark;
            if (room == seatRoom || room == childRoom) return RoomLight.Lit;
            return visited || night >= 2 ? RoomLight.Dim : RoomLight.Dark;
        }
    }
}
