namespace api.Tools.DateAndTime.Dtos;

public class HolidaysDto
{
    public int Year { get; set; }
    public List<HolidayDto> Holidays { get; set; } = [];
}
