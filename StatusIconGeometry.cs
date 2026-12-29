using System;
using System.Collections.Generic;

namespace MiniRealisticAirways;

// Coordinates are in the source artwork's view box. Only this geometry defines
// the outline. The renderer samples a solid colour or a two-band fuel palette.
internal sealed class StatusIconGeometry
{
    internal readonly List<(float x, float y)> Points = new();
    internal readonly List<ushort> Indices = new();

    private void Triangle(int a, int b, int c)
    {
        var p = Points[a]; var q = Points[b]; var r = Points[c];
        float area = (q.x - p.x) * (r.y - p.y) - (r.x - p.x) * (q.y - p.y);
        if (Math.Abs(area) < .00001f) return;
        Indices.Add((ushort)a);
        Indices.Add((ushort)(area > 0 ? c : b));
        Indices.Add((ushort)(area > 0 ? b : c));
    }

    private void Quad((float,float) a, (float,float) b, (float,float) c, (float,float) d)
    {
        int first = Points.Count;
        Points.Add(a); Points.Add(b); Points.Add(c); Points.Add(d);
        Triangle(first, first + 1, first + 2);
        Triangle(first, first + 2, first + 3);
    }

    // Sweep just the contour vertices (not texture rows). Pairing crossings
    // by parity leaves the handle and both oil drops genuinely transparent.
    internal static StatusIconGeometry Fuel()
    {
        var icon = new StatusIconGeometry();
        var paths = new List<(float x, float y)[]>
        {
            new (float,float)[] {
                (37,101),(38,96),(41,92),(58,79),(55,74),(55,72),(85,56),(90,63),
                (96,61),(110,36),(113,32),(118,29),(195,29),(200,31),(204,35),
                (213,51),(215,57),(215,221),(214.5f,225),(213,229),(210,233),
                (206,236),(201,237),(51,237),(46,236),(42,233),(39,229),(37.5f,225),(37,221)
            },
            new (float,float)[] {
                (43,55),(44,52),(74,35),(77,36),(85,50),(84,52),
                (52,70),(49,69),(43,57)
            },
            new (float,float)[] {
                (120,63),(128,47),(131,44),(135,43),(184,43),(188,44),(190,47),
                (191,51),(191,66),(190,70),(187,72),(183,73),(127,73),
                (123,72),(121,69),(120,66)
            }
        };
        void Drop(float x, float tip, float center, float radius)
        {
            var contour = new List<(float,float)> { (x,tip) };
            double tangent = Math.Asin(radius / (center - tip));
            for (int i=0; i<=20; i++)
            {
                double angle = -tangent + i * (Math.PI + 2*tangent) / 20;
                contour.Add((x + radius*(float)Math.Cos(angle), center + radius*(float)Math.Sin(angle)));
            }
            paths.Add(contour.ToArray());
        }
        Drop(119,106,176,26);
        Drop(152,103,139,12.5f);

        var levels = new SortedSet<float>();
        foreach (var path in paths) foreach (var point in path) levels.Add(point.y);
        var edges = new List<(float x0,float x1)>();
        float y0=levels.Min;
        foreach (float y1 in levels)
        {
            if (y1 <= y0) continue;
            edges.Clear();
            foreach (var path in paths)
            {
                var a = path[path.Length-1];
                foreach (var b in path)
                {
                    if (Math.Min(a.y,b.y) <= y0 && Math.Max(a.y,b.y) >= y1)
                    {
                        float slope = (b.x-a.x)/(b.y-a.y);
                        edges.Add((a.x+(y0-a.y)*slope, a.x+(y1-a.y)*slope));
                    }
                    a=b;
                }
            }
            edges.Sort((u,v)=>(u.x0+u.x1).CompareTo(v.x0+v.x1));
            for (int k=0;k<edges.Count;k+=2)
            {
                var l=edges[k]; var r=edges[k+1];
                icon.Quad((l.x0,256-y0),(r.x0,256-y0),(r.x1,256-y1),(l.x1,256-y1));
            }
            y0=y1;
        }
        return icon;
    }

    // The original engine uses a four-unit rim, a hub and seven swept blades.
    internal static StatusIconGeometry Engine()
    {
        var icon=new StatusIconGeometry();
        (float,float) Polar(float radius, double theta) =>
            (24+radius*(float)Math.Cos(theta),24+radius*(float)Math.Sin(theta));
        const int steps=112;
        for (int i=0; i<steps; i++)
        {
            double a=i*2*Math.PI/steps, b=(i+1)*2*Math.PI/steps;
            icon.Quad(Polar(17,a),Polar(21,a),Polar(21,b),Polar(17,b));
            icon.Quad((24,24),Polar(4,a),Polar(4,b),(24,24));
        }
        for (int blade=0; blade<7; blade++)
        {
            (float,float) At(float radius,int side) => Polar(radius,((2*blade+side)*Math.PI-radius*.21)/7);
            for (int i=0;i<16;i++)
            {
                float r=3.9f+i*(15f-3.9f)/16, s=3.9f+(i+1)*(15f-3.9f)/16;
                icon.Quad(At(r,0),At(r,1),At(s,1),At(s,0));
            }
        }
        return icon;
    }

    internal static StatusIconGeometry Collision()
    {
        var icon=new StatusIconGeometry();
        icon.Quad((4,21),(23,21),(23,25),(4,25));
        icon.Quad((22,15),(30,23),(22,31),(22,15));
        icon.Quad((28,7),(9,7),(9,11),(28,11));
        icon.Quad((10,1),(2,9),(10,17),(10,1));
        return icon;
    }

    internal static StatusIconGeometry Runway(bool closed)
    {
        var icon=new StatusIconGeometry();
        if (closed)
        {
            icon.Quad((3,5.5f),(5.5f,3),(29,26.5f),(26.5f,29));
            icon.Quad((3,26.5f),(5.5f,29),(29,5.5f),(26.5f,3));
        }
        else
        {
            icon.Quad((3,15),(10,15),(10,18),(3,18));
            icon.Quad((9,10.5f),(15,16.5f),(9,22.5f),(9,10.5f));
            icon.Quad((29,15),(22,15),(22,18),(29,18));
            icon.Quad((23,10.5f),(17,16.5f),(23,22.5f),(23,10.5f));
        }
        return icon;
    }
}
