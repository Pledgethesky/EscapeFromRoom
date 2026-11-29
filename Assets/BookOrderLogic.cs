using System.Collections.Generic;
public static class BookOrderLogic
{
    public static readonly string[] Records={
        "보라색 책의 바로 오른쪽에는\n초록색 책이 놓여 있다.",
        "초록색 책의 바로 오른쪽에는\n노란색 책이 놓여 있다.",
        "노란색 책은 초록색 책보다 왼쪽에,\n초록색 책은 보라색 책보다 왼쪽에 있다.",
        "노란색 책의 바로 오른쪽에는\n빨간색 책이 놓여 있다."
    };
    public const string Rule="네 기록 중 정확히 하나가 거짓이다.\n거짓 기록의 주장은 모두 거짓이다.";
    public static bool[][] Evaluate(IReadOnlyList<int> order)
    {
        if(order==null||order.Count!=4)return null;var position=new int[4];var seen=new bool[4];
        for(int i=0;i<4;i++){int book=order[i];if(book<0||book>=4||seen[book])return null;seen[book]=true;position[book]=i;}
        int purple=position[0],green=position[1],yellow=position[2],red=position[3];
        return new[]{new[]{purple+1==green},new[]{green+1==yellow},new[]{yellow<green,green<purple},new[]{yellow+1==red}};
    }
    public static bool IsValidOrder(IReadOnlyList<int> order)
    {
        var records=Evaluate(order);if(records==null)return false;int trueRecords=0,falseRecords=0;
        foreach(var record in records){bool allTrue=true,allFalse=true;foreach(bool claim in record){allTrue&=claim;allFalse&=!claim;}if(allTrue)trueRecords++;else if(allFalse)falseRecords++;}
        return trueRecords==3&&falseRecords==1;
    }
}
