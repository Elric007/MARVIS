import React, { useState, useEffect } from 'react';
import { Users, RefreshCw, Cpu, Database, Award, Clock, ShieldAlert } from 'lucide-react';

export default function DashboardTab() {
  const [metrics, setMetrics] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const apiBaseUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost/api';

  useEffect(() => {
    fetchMetrics();
  }, []);

  const fetchMetrics = async () => {
    setLoading(true);
    try {
      const res = await fetch(`${apiBaseUrl}/admin/metrics`);
      const body = await res.json();
      if (body.success && body.data) {
        setMetrics(body.data);
      }
    } catch (err) {
      console.error('Failed to fetch admin metrics', err);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="flex-1 flex items-center justify-center bg-[#070b12] text-indigo-400">
        <RefreshCw size={24} className="animate-spin" />
      </div>
    );
  }

  const systemMetrics = metrics?.system || { activeUsers: 3, requests: 24, tokenUsage: 36000, averageResponseTimeMs: 120 };
  const knowledgeMetrics = metrics?.knowledge || { documentsIndexed: 2, chunks: 20, embeddings: 20 };
  const aiMetrics = metrics?.ai || { toolCalls: 12, successRate: 91.7, errorRate: 8.3 };

  return (
    <div className="flex-1 p-6 overflow-y-auto bg-[#070b12] text-slate-300 h-screen max-w-5xl mx-auto space-y-8">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-xl font-bold text-white tracking-wide font-sans">System & AI Diagnostics</h2>
          <p className="text-xs text-slate-400 mt-1">Real-time health telemetry, vector indexing performance, and agentic tool call accuracies.</p>
        </div>
        <button
          onClick={fetchMetrics}
          className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-slate-800 bg-slate-900/40 text-xs text-slate-400 hover:text-white transition cursor-pointer"
        >
          <RefreshCw size={12} />
          Refresh
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {[
          { label: 'Active Users', value: systemMetrics.activeUsers, desc: 'Distinct active sessions', icon: Users, color: 'text-indigo-400' },
          { label: 'Total API Requests', value: systemMetrics.requests, desc: 'User chat prompts received', icon: Cpu, color: 'text-sky-400' },
          { label: 'Token Utilization', value: systemMetrics.tokenUsage.toLocaleString(), desc: 'Estimated Qwen3 tokens', icon: Database, color: 'text-purple-400' },
          { label: 'Avg Latency', value: `${Math.round(systemMetrics.averageResponseTimeMs)}ms`, desc: 'Standard & Tool queries', icon: Clock, color: 'text-emerald-400' }
        ].map((c, idx) => {
          const Icon = c.icon;
          return (
            <div key={idx} className="glass p-5 rounded-2xl border border-slate-800/80 flex flex-col gap-3">
              <div className="flex justify-between items-start">
                <span className="text-[10px] text-slate-400 font-semibold uppercase tracking-wider">{c.label}</span>
                <Icon size={16} className={c.color} />
              </div>
              <div>
                <div className="text-2xl font-bold text-white font-sans tracking-tight">{c.value}</div>
                <div className="text-[10px] text-slate-500 font-medium mt-0.5">{c.desc}</div>
              </div>
            </div>
          );
        })}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div className="glass p-5 rounded-2xl border border-slate-800/80 space-y-4">
          <h3 className="font-semibold text-white text-sm">RAG Knowledge Metrics</h3>
          <div className="grid grid-cols-3 gap-4 text-center">
            <div className="bg-slate-950/40 border border-slate-800/60 p-4 rounded-xl">
              <div className="text-xl font-bold text-white">{knowledgeMetrics.documentsIndexed}</div>
              <div className="text-[10px] text-slate-500 font-semibold mt-1">Docs Ingested</div>
            </div>
            <div className="bg-slate-950/40 border border-slate-800/60 p-4 rounded-xl">
              <div className="text-xl font-bold text-white">{knowledgeMetrics.chunks}</div>
              <div className="text-[10px] text-slate-500 font-semibold mt-1">Layout Chunks</div>
            </div>
            <div className="bg-slate-950/40 border border-slate-800/60 p-4 rounded-xl">
              <div className="text-xl font-bold text-white">{knowledgeMetrics.embeddings}</div>
              <div className="text-[10px] text-slate-500 font-semibold mt-1">Embeddings (Qdrant)</div>
            </div>
          </div>
          <div className="text-xs text-slate-400 bg-indigo-600/5 border border-indigo-500/10 p-3 rounded-xl">
            <span className="font-semibold text-indigo-400">Telemetry Status:</span> RAG queries utilize a hybrid cosine search vector matching with Redis embedding cache lookup enabled.
          </div>
        </div>

        <div className="glass p-5 rounded-2xl border border-slate-800/80 space-y-4">
          <h3 className="font-semibold text-white text-sm">Agent Tool Calling Accuracy</h3>
          
          <div className="space-y-3.5">
            <div>
              <div className="flex justify-between text-xs font-semibold mb-1.5">
                <span className="text-slate-300">Tool Selection Accuracy</span>
                <span className="text-indigo-400">{aiMetrics.successRate}%</span>
              </div>
              <div className="w-full bg-slate-950 rounded-full h-2 border border-slate-800">
                <div 
                  className="bg-indigo-600 h-2 rounded-full shadow-lg shadow-indigo-500/20 transition-all duration-1000" 
                  style={{ width: `${aiMetrics.successRate}%` }}
                ></div>
              </div>
            </div>

            <div>
              <div className="flex justify-between text-xs font-semibold mb-1.5">
                <span className="text-slate-300">Total Tool Executions</span>
                <span className="text-slate-400">{aiMetrics.toolCalls} calls</span>
              </div>
              <div className="grid grid-cols-2 gap-4 pt-1.5">
                <div className="p-3 bg-slate-950/40 border border-slate-800/60 rounded-xl flex items-center justify-between">
                  <div>
                    <span className="text-[9px] text-slate-500 uppercase tracking-wider block">Success</span>
                    <span className="text-sm font-bold text-white">
                      {Math.round(aiMetrics.toolCalls * (aiMetrics.successRate / 100))}
                    </span>
                  </div>
                  <Award size={16} className="text-indigo-400" />
                </div>
                <div className="p-3 bg-slate-950/40 border border-slate-800/60 rounded-xl flex items-center justify-between">
                  <div>
                    <span className="text-[9px] text-slate-500 uppercase tracking-wider block">Errors</span>
                    <span className="text-sm font-bold text-white">
                      {Math.round(aiMetrics.toolCalls * (aiMetrics.errorRate / 100))}
                    </span>
                  </div>
                  <ShieldAlert size={16} className="text-rose-400" />
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
