import React, { useState, useEffect, useRef } from 'react';
import * as signalR from '@microsoft/signalr';
import { Send, Loader2, Play } from 'lucide-react';

interface ChatTabProps {
  userRole: string;
}

interface Message {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  isStreaming?: boolean;
  agentState?: any;
}

interface AgentStateUpdate {
  stepName: string;
  details: string;
  toolName: string;
  toolInput: string;
}

export default function ChatTab({ userRole }: ChatTabProps) {
  const [messages, setMessages] = useState<Message[]>([]);
  const [input, setInput] = useState('');
  const [conversationId, setConversationId] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [connection, setConnection] = useState<signalR.HubConnection | null>(null);
  const [agentState, setAgentState] = useState<AgentStateUpdate | null>(null);

  const messagesEndRef = useRef<HTMLDivElement>(null);
  const apiBaseUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost/api';

  const fetchMessages = async (targetId: string) => {
    if (!targetId) return;
    try {
      const res = await fetch(`${apiBaseUrl}/conversations/${targetId}/messages`);
      const body = await res.json();
      if (body.success && body.data) {
        setMessages(body.data.map((m: any) => ({
          id: m.id,
          role: m.role,
          content: m.content,
          agentState: m.agentStateUpdateJson ? JSON.parse(m.agentStateUpdateJson) : null
        })));
      }
    } catch (err) {
      console.error('Failed to fetch messages', err);
    }
  };

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, agentState]);

  useEffect(() => {
    const hubUrl = apiBaseUrl.replace('/api', '') + '/chathub';
    const conn = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect()
      .build();

    conn.start()
      .then(() => {
        setConnection(conn);
      })
      .catch(err => console.error('SignalR connection error: ', err));

    return () => {
      conn.stop();
    };
  }, [apiBaseUrl]);

  useEffect(() => {
    const initChat = async () => {
      try {
        const createRes = await fetch(`${apiBaseUrl}/conversations`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', 'Role': userRole },
          body: JSON.stringify({ title: 'Workspace Chat' })
        });
        const data = await createRes.json();
        if (data.success && data.data) {
          const id = data.data.id;
          setConversationId(id);
          fetchMessages(id);
        }
      } catch (err) {
        console.error('Failed to init chat session', err);
      }
    };

    initChat();
  }, [apiBaseUrl, userRole]);

  useEffect(() => {
    if (connection && conversationId) {
      connection.invoke('JoinConversation', conversationId)
        .catch(err => console.error('Failed to join SignalR conversation group', err));
    }
  }, [connection, conversationId]);

  useEffect(() => {
    if (!connection || !conversationId) return;

    connection.on('StateUpdate', (data: any) => {
      if (data.conversationId === conversationId) {
        setAgentState({
          stepName: data.stepName,
          details: data.details,
          toolName: data.toolName,
          toolInput: data.toolInput
        });
      }
    });

    connection.on('ReceiveToken', (data: any) => {
      if (data.conversationId === conversationId && data.token === '[DONE]') {
        fetchMessages(conversationId);
        setAgentState(null);
        setIsLoading(false);
      }
    });

    return () => {
      connection.off('StateUpdate');
      connection.off('ReceiveToken');
    };
  }, [connection, conversationId]);

  const handleSendMessage = async (text: string) => {
    if (!text.trim() || !conversationId || isLoading) return;

    setInput('');
    setIsLoading(true);
    setAgentState({
      stepName: 'Queueing',
      details: 'Sending query to MARVIS orchestrator...',
      toolName: 'None',
      toolInput: ''
    });

    setMessages(prev => [...prev, { id: Date.now().toString(), role: 'user', content: text }]);

    try {
      const res = await fetch(`${apiBaseUrl}/conversations/${conversationId}/messages`, {
        method: 'POST',
        headers: { 
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${userRole}` // Inject Role as Bearer for fallback identification
        },
        body: JSON.stringify({ content: text })
      });

      // Fallback in case SignalR is not connected:
      if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        if (res.ok) {
          await fetchMessages(conversationId);
        } else {
          console.error('Failed to send message: HTTP status ', res.status);
        }
        setAgentState(null);
        setIsLoading(false);
      }
    } catch (err) {
      console.error(err);
      setAgentState(null);
      setIsLoading(false);
    }
  };

  const quickPrompts = [
    'Check my leave balance',
    'Apply leave for tomorrow (Annual)',
    'Create a high priority ticket: Cannot log in to GitLab',
    'Generate leaves excel report'
  ];

  return (
    <div className="flex-1 flex overflow-hidden h-screen bg-[#070b12]">
      <div className="flex-1 flex flex-col justify-between h-full relative">
        <div className="flex-1 overflow-y-auto p-6 space-y-4">
          {messages.length === 0 ? (
            <div className="h-full flex flex-col items-center justify-center text-center max-w-md mx-auto space-y-4">
              <div className="h-12 w-12 rounded-2xl bg-indigo-600/10 border border-indigo-500/20 flex items-center justify-center text-indigo-400 font-bold text-xl glow">
                M
              </div>
              <h2 className="text-lg font-semibold text-white">How can MARVIS help you today?</h2>
              <p className="text-xs text-slate-400">
                I can check your leaves, generate Excel exports, file IT support tickets, query databases, or execute secure API workflows.
              </p>
              <div className="grid grid-cols-2 gap-2 w-full pt-4">
                {quickPrompts.map((p, idx) => (
                  <button
                    key={idx}
                    onClick={() => handleSendMessage(p)}
                    className="text-left p-3 rounded-xl border border-slate-800/80 bg-slate-900/30 hover:bg-slate-900/70 hover:border-indigo-500/30 text-xs text-slate-300 font-medium transition cursor-pointer"
                  >
                    {p}
                  </button>
                ))}
              </div>
            </div>
          ) : (
            <div className="space-y-4 max-w-3xl mx-auto pb-10">
              {messages.map((m) => {
                const isUser = m.role === 'user';
                return (
                  <div key={m.id} className={`flex gap-4 ${isUser ? 'justify-end' : 'justify-start'}`}>
                    {!isUser && (
                      <div className="h-8 w-8 rounded-lg bg-indigo-600 flex items-center justify-center text-white font-bold text-sm shrink-0">
                        M
                      </div>
                    )}
                    <div className={`max-w-[85%] rounded-2xl px-4 py-3 text-sm border ${
                      isUser
                        ? 'bg-indigo-600/10 border-indigo-500/30 text-white font-medium'
                        : 'bg-slate-900/50 border-slate-800/80 text-slate-100'
                    }`}>
                      <div className="whitespace-pre-wrap leading-relaxed">{m.content}</div>
                      
                      {!isUser && m.agentState && m.agentState.selectedTool !== 'None' && (
                        <div className="mt-3 pt-2.5 border-t border-slate-800/80 text-xs text-slate-400 flex flex-col gap-1.5 font-mono">
                          <div className="flex items-center gap-1.5 text-indigo-400">
                            <span className="h-1.5 w-1.5 rounded-full bg-indigo-400 animate-pulse"></span>
                            <span>Tool Called: {m.agentState.selectedTool}</span>
                          </div>
                          <div className="bg-slate-950/80 p-2 rounded-lg text-[10px] truncate max-w-full">
                            Input: {m.agentState.toolInput}
                          </div>
                        </div>
                      )}
                    </div>
                    {isUser && (
                      <div className="h-8 w-8 rounded-lg bg-slate-800 flex items-center justify-center text-slate-300 font-semibold text-xs shrink-0">
                        ME
                      </div>
                    )}
                  </div>
                );
              })}

              {isLoading && agentState && (
                <div className="flex gap-4 justify-start">
                  <div className="h-8 w-8 rounded-lg bg-indigo-600 flex items-center justify-center text-white font-bold text-sm shrink-0">
                    M
                  </div>
                  <div className="bg-slate-900/20 border border-indigo-500/10 rounded-2xl px-4 py-3 text-sm text-slate-300 flex items-center gap-3">
                    <Loader2 size={16} className="text-indigo-400 animate-spin" />
                    <span className="font-medium">MARVIS: {agentState.stepName} - {agentState.details}</span>
                  </div>
                </div>
              )}
            </div>
          )}
          <div ref={messagesEndRef} />
        </div>

        <div className="p-4 border-t border-slate-800/60 bg-[#080d16]/80 backdrop-blur-md sticky bottom-0">
          <form
            onSubmit={(e) => { e.preventDefault(); handleSendMessage(input); }}
            className="max-w-3xl mx-auto flex gap-2 relative bg-slate-900/60 border border-slate-800/80 rounded-xl p-1 focus-within:border-indigo-500/40 transition"
          >
            <input
              type="text"
              value={input}
              onChange={(e) => setInput(e.target.value)}
              placeholder="Ask MARVIS..."
              disabled={isLoading}
              className="flex-1 bg-transparent px-3 py-2 text-sm text-white focus:outline-none placeholder-slate-500"
            />
            <button
              type="submit"
              disabled={isLoading || !input.trim()}
              className="h-8 w-8 rounded-lg bg-indigo-600 hover:bg-indigo-500 disabled:opacity-40 flex items-center justify-center text-white transition shrink-0 cursor-pointer"
            >
              <Send size={14} />
            </button>
          </form>
        </div>
      </div>

      {isLoading && agentState && (
        <div className="w-80 border-l border-slate-800/60 bg-[#080c14] p-4 flex flex-col gap-4 text-slate-300 font-sans">
          <div className="flex items-center gap-2 border-b border-slate-800/80 pb-3">
            <Play size={16} className="text-indigo-400 animate-pulse" />
            <h3 className="font-semibold text-white text-sm">Agent Graph Execution</h3>
          </div>

          <div className="space-y-4 relative pl-3 border-l border-slate-800/80">
            <div className="relative">
              <span className={`absolute -left-[17px] top-0.5 h-2 w-2 rounded-full border ${
                agentState.stepName === 'Intent Analysis' 
                  ? 'bg-indigo-400 border-indigo-400 animate-ping' 
                  : 'bg-indigo-600 border-indigo-600'
              }`}></span>
              <div className="text-xs font-semibold text-white">Intent Analysis</div>
              <div className="text-[10px] text-slate-400 mt-0.5">
                {agentState.stepName === 'Intent Analysis' ? agentState.details : 'Completed'}
              </div>
            </div>

            <div className="relative">
              <span className={`absolute -left-[17px] top-0.5 h-2 w-2 rounded-full border ${
                agentState.stepName === 'Tool Selection' 
                  ? 'bg-indigo-400 border-indigo-400 animate-ping' 
                  : agentState.stepName === 'Intent Analysis' ? 'bg-slate-800 border-slate-800' : 'bg-indigo-600 border-indigo-600'
              }`}></span>
              <div className="text-xs font-semibold text-white">Tool Selection</div>
              <div className="text-[10px] text-slate-400 mt-0.5">
                {agentState.stepName === 'Tool Selection' ? agentState.details : 'Pending selection'}
              </div>
            </div>

            {agentState.toolName !== 'None' && (
              <div className="relative">
                <span className={`absolute -left-[17px] top-0.5 h-2 w-2 rounded-full border ${
                  agentState.stepName === 'Tool Execution' 
                    ? 'bg-indigo-400 border-indigo-400 animate-ping' 
                    : agentState.stepName === 'Result Validation' || agentState.stepName === 'Response Generation' ? 'bg-indigo-600 border-indigo-600' : 'bg-slate-800 border-slate-800'
                }`}></span>
                <div className="text-xs font-semibold text-white">Tool Call ({agentState.toolName})</div>
                <div className="text-[10px] text-slate-400 mt-0.5 truncate max-w-full">
                  {agentState.stepName === 'Tool Execution' ? agentState.details : 'Pending execution'}
                </div>
              </div>
            )}

            {agentState.toolName !== 'None' && (
              <div className="relative">
                <span className={`absolute -left-[17px] top-0.5 h-2 w-2 rounded-full border ${
                  agentState.stepName === 'Result Validation' 
                    ? 'bg-indigo-400 border-indigo-400 animate-ping' 
                    : agentState.stepName === 'Response Generation' ? 'bg-indigo-600 border-indigo-600' : 'bg-slate-800 border-slate-800'
                }`}></span>
                <div className="text-xs font-semibold text-white">Result Validation</div>
                <div className="text-[10px] text-slate-400 mt-0.5">
                  {agentState.stepName === 'Result Validation' ? agentState.details : 'Pending validation'}
                </div>
              </div>
            )}

            <div className="relative">
              <span className={`absolute -left-[17px] top-0.5 h-2 w-2 rounded-full border ${
                agentState.stepName === 'Response Generation' 
                  ? 'bg-indigo-400 border-indigo-400 animate-ping' 
                  : 'bg-slate-800 border-slate-800'
              }`}></span>
              <div className="text-xs font-semibold text-white">Response Formulation</div>
              <div className="text-[10px] text-slate-400 mt-0.5">
                {agentState.stepName === 'Response Generation' ? agentState.details : 'Pending output drafting'}
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
